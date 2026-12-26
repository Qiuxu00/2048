using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace Game2048
{
    public sealed class Entry
    {
        public DateTime Utc;
        public int Moves, Points, MaxTile;
        public double Difficulty;
        public int LabScore {get{return (int)(MaxTile*(1+Difficulty));}}
        public long Elapsed;
        public bool Won;
        // Keep unopened games at 11 bytes per move. Only a requested review
        // needs the mutable Turn objects used by the solver and chart.
        byte[] packed;
        Turn[] turns;
        public Turn[] Turns
        {
            get
            {
                if(packed!=null)
                {
                    var decoded=new Turn[packed.Length/11];
                    for(int i=0;i<decoded.Length;i++)
                    {
                        int offset=i*11;
                        var turn=decoded[i]=new Turn(BitConverter.ToUInt64(packed,offset)){Played=(Dir)packed[offset+8]};
                        if(packed[offset+9]!=255) turn.Estimate=new Forecast(packed[offset+9],packed[offset+10]);
                    }
                    turns=decoded;
                    packed=null;
                }
                return turns;
            }
            set {turns=value;packed=null;}
        }
        public bool HasReplay {get {return packed!=null ? packed.Length/11==Moves : turns!=null && turns.Length==Moves;}}
        public int Score { get {return Won ? 10000-Moves : 0;} }
        public override string ToString()
        {
            if(MaxTile>0) return Utc.Ticks+",infinity,"+MaxTile;
            string summary=String.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5}",
                Utc.Ticks,Won?1:0,Moves,Elapsed,Points,Score);
            if(!HasReplay) return summary;
            if(packed!=null) return summary+",v2:"+Convert.ToBase64String(packed);
            // Version 2 replaces legacy estimates while retaining the same record layout. packed board, played direction, AI direction, win percent.
            using(var stream=new MemoryStream())
            using(var writer=new BinaryWriter(stream))
            {
                foreach(Turn turn in Turns)
                {
                    writer.Write(turn.Board);
                    writer.Write((byte)turn.Played);
                    writer.Write((byte)(turn.Estimate.HasValue ? turn.Estimate.Value.Ai : 255));
                    writer.Write((byte)(turn.Estimate.HasValue ? turn.Estimate.Value.Percent : 255));
                }
                return summary+",v2:"+Convert.ToBase64String(stream.ToArray());
            }
        }
        static byte[] Decode(string data,int moves)
        {
            bool current=data.StartsWith("v2:");
            if(moves>10000 || (!current && !data.StartsWith("v1:")) || data.Length>150000) return null;
            byte[] bytes;
            try {bytes=Convert.FromBase64String(data.Substring(3));}
            catch(FormatException) {return null;}
            if(bytes.Length!=moves*11) return null;
            for(int i=0;i<moves;i++)
            {
                int offset=i*11;
                ulong b=BitConverter.ToUInt64(bytes,offset);
                int played=bytes[offset+8],ai=bytes[offset+9],percent=bytes[offset+10],gain;
                for(int j=0;j<16;j++) if(Board.At(b,j)>10) return null;
                if(played>3 || Board.Slide(b,(Dir)played,out gain)==b) return null;
                if(!current || ai>3 || percent>100 || Board.Slide(b,(Dir)ai,out gain)==b)
                    bytes[offset+9]=bytes[offset+10]=255;
            }
            return bytes;
        }
        public static Entry Parse(string line)
        {
            string[] a=line.Split(',');
            int moves,points;
            long ticks,ms;
            if(a.Length==3 && a[1]=="infinity" && long.TryParse(a[0],out ticks) && ticks>=0 && ticks<=DateTime.MaxValue.Ticks
                && int.TryParse(a[2],out points) && points>=2 && points<=131072 && (points&(points-1))==0)
                return new Entry{Utc=new DateTime(ticks,DateTimeKind.Utc),MaxTile=points};
            if(a.Length<6 || !long.TryParse(a[0],out ticks) || ticks<0 || ticks>DateTime.MaxValue.Ticks
                || !int.TryParse(a[2],out moves) || !long.TryParse(a[3],out ms) || !int.TryParse(a[4],out points)
                || moves<=0 || ms<0 || points<0 || (a[1]!="1" && a[1]!="0")) return null;
            return new Entry {Utc=new DateTime(ticks,DateTimeKind.Utc), Won=a[1]=="1",Moves=moves,Elapsed=ms,Points=points,
                packed=a.Length>6?Decode(a[6],moves):null};
        }
    }
    public sealed class History
    {
        readonly string file;
        readonly Func<DateTime> now;
        public History() : this(DefaultFile(),()=>DateTime.UtcNow) {}
        static string DefaultFile()
        {
            string root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            // Continue using v1.0.0 records and their locks when upgrading.
            string legacy=Path.Combine(root,"Heguang2048","history.csv");
            if(File.Exists(legacy) || File.Exists(legacy+".lab")) return legacy;
            return Path.Combine(root,"Qiuxu00","2048","history.csv");
        }
        public History(string path,Func<DateTime> time) {file=path;now=time;}
        public List<Entry> Read() { return Update(null); }
        public List<Entry> Append(Game game)
        {
            if(game.Lab) return LabRecords(game);
            if(game.Active || game.Practice || game.Saved) return Read();
            game.SavedUtc=now();
            var entry=game.Infinity ? new Entry{Utc=game.SavedUtc,MaxTile=game.MaxTile} :
                new Entry { Utc=game.SavedUtc, Moves=game.Moves, Elapsed=game.Elapsed,Points=game.Points,Won=game.State==Result.Won,Turns=game.Replay.ToArray() };
            var items=Update(entry);
            game.Saved=true;
            return items;
        }
        static void WriteRecords(string path,IEnumerable<string> lines)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                File.WriteAllLines(temp,lines);
                if(File.Exists(path)) File.Replace(temp,path,null);
                else File.Move(temp,path);
            }
            finally {if(File.Exists(temp)) File.Delete(temp);}
        }
        // The permanent leaderboard has its own file, outside 30-day retention.
        public List<Entry> LabRecords(Game game=null)
        {
            string path=file+".lab";
            using(var gate=new Mutex(false,"Local\\Heguang2048Lab"))
            {
                try {if(!gate.WaitOne(2000)) throw new IOException("Leaderboard busy");}
                catch(AbandonedMutexException) {}
                try
                {
                    var list=new List<Entry>();
                    if(File.Exists(path))
                        foreach(string row in File.ReadLines(path))
                        {
                            var a=row.Split(',');
                            int tile;
                            double difficulty;
                            if(a.Length==2 && int.TryParse(a[0],out tile) && tile>=2 && tile<=131072 &&
                                (tile&(tile-1))==0 &&
                                double.TryParse(a[1],NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out difficulty) &&
                                difficulty>=0 && difficulty<=10.5 && difficulty*2==Math.Truncate(difficulty*2))
                                list.Add(new Entry{MaxTile=tile,Difficulty=difficulty});
                        }
                    bool save=game!=null && game.Lab && !game.Active && !game.Saved;
                    if(save) list.Add(new Entry{MaxTile=game.MaxTile,Difficulty=game.Options.Difficulty});
                    var best=list.OrderByDescending(e=>e.LabScore).Take(15).ToList();
                    if(save)
                    {
                        WriteRecords(path,best.Select(e=>e.MaxTile+","+e.Difficulty.ToString("0.#",CultureInfo.InvariantCulture)));
                        game.Saved=true;
                    }
                    return best;
                }
                finally {gate.ReleaseMutex();}
            }
        }
        public static List<Entry> Ranked(IEnumerable<Entry> items)
        {
            return items.Where(x=>x.Won).OrderByDescending(x=>x.Score).ThenBy(x=>x.Elapsed).ToList();
        }
        public List<Entry> SaveReview(Entry entry) {return Update(null,entry);}
        List<Entry> Update(Entry add,Entry revised=null)
        {
            using(var gate=new Mutex(false,"Local\\Heguang2048RecordsV1"))
            {
                try { if(!gate.WaitOne(2000)) throw new IOException("记录正被占用"); }
                catch(AbandonedMutexException) {}
                try
                {
                    DateTime expires=now().AddDays(-30);
                    var items=new List<Entry>();
                    bool expired=false;
                    if(File.Exists(file))
                        foreach(string line in File.ReadLines(file))
                        {
                            var entry=Entry.Parse(line);
                            if(entry!=null && entry.Utc>expires) items.Add(entry);
                            else expired=true;
                        }
                    if(add!=null) items.Add(add);
                    if(revised!=null && revised.HasReplay)
                    {
                        var match=items.Find(x=>x.Utc==revised.Utc && x.Moves==revised.Moves && x.Elapsed==revised.Elapsed && x.Points==revised.Points);
                        if(match!=null) match.Turns=revised.Turns;
                    }
                    if(add!=null || revised!=null || expired)
                        WriteRecords(file,items.Select(x=>x.ToString()));
                    items.Reverse();
                    return items.OrderByDescending(x=>x.Utc).ToList();
                }
                finally {gate.ReleaseMutex();}
            }
        }
    }
}
