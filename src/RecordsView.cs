using System;
using System.Linq;
using System.Drawing;

namespace Game2048
{
    public partial class Window
    {
        System.Collections.Generic.List<Entry> HistoryItems()
        {
            if(infinityPage) return records.Where(a=>a.MaxTile>0).OrderByDescending(a=>a.MaxTile).ToList();
            return ranking?History.Ranked(records):records.Where(a=>a.MaxTile==0).ToList();
        }
        void DrawHistory()
        {
            Rect(Alpha(23,Ink),60,51,872,548);
            Rect(Paper,56,42,872,548);
            TextAt("HISTORY",101,97,37,Ink,true);
            TextAt("30 DAYS",288,105,12,Sub,true);
            Button("back","BACK",798,74,84,42);
            Rule(Ink,102,141,780,2);
            Tab("all","ALL",102,72,!ranking && !infinityPage);
            Tab("rank","RANKING",197,102,ranking);
            Tab("infinity","INFINITY",325,100,infinityPage);
            var items=HistoryItems();
            int pages=Math.Max(1,(items.Count+PageSize-1)/PageSize);
            page=Math.Min(page,pages-1);
            if(items.Count==0)
            {
                TextAt(storageError?"HISTORY UNAVAILABLE":ranking?"NO WINS":"NO RECORDS",492,350,17,Sub,true,0);
            }
            else
            {
                int[] x={104,209,377,560,660,755};
                string[] labels={ranking?"RANK":"RESULT","DATE","TIME","MOVES","SCORE","FINAL"};
                if(infinityPage) labels=new[]{"RANK","DATE","BEST TILE"};
                for(int i=0;i<labels.Length;i++)
                    TextAt(labels[i],x[i],224,12,Sub,true,i<3?-1:1);
                int rank=1;
                for(int i=0;i<Math.Min((page+1)*PageSize,items.Count);i++)
                {
                    Entry a=items[i];
                    if(infinityPage && i>0 && items[i-1].MaxTile!=a.MaxTile) rank=i+1;
                    if(ranking && i>0 && (items[i-1].Moves!=a.Moves || items[i-1].Elapsed!=a.Elapsed)) rank=i+1;
                    if(i<page*PageSize) continue;
                    int y=259+i%PageSize*34;
                    string id="entry"+i;
                    if(a.HasReplay)
                    {
                        hits[id]=new RectangleF(102,y-16,780,33);
                        if(hover==id) Rect(Alpha(22,Moss),102,y-16,780,33);
                        TextAt("REVIEW",880,y,12,Moss,true,1);
                    }
                    Rule(Line,102,y-17,780);
                    if(infinityPage)
                    {
                        TextAt(rank.ToString("00"),x[0],y,14,Moss,true);
                        TextAt(a.Utc.ToLocalTime().ToString("MM.dd   HH:mm:ss"),x[1],y,15,Ink,false,-1,"Bahnschrift");
                        TextAt(a.MaxTile.ToString(),x[2],y,16,Ink,true);
                        continue;
                    }
                    TextAt(ranking?rank.ToString("00"):a.Won?"WON":"LOST",x[0],y,14,a.Won?Moss:Rust,true);
                    TextAt(a.Utc.ToLocalTime().ToString("MM.dd   HH:mm:ss"),x[1],y,15,Ink,false,-1,"Bahnschrift");
                    TextAt(TimeText(a.Elapsed,true),x[2],y,15,Ink,false,-1,"Bahnschrift");
                    TextAt(a.Moves.ToString(),x[3],y,15,Ink,false,1,"Bahnschrift");
                    TextAt(a.Points.ToString(),x[4],y,15,Ink,false,1,"Bahnschrift");
                    TextAt(a.Score.ToString(),x[5],y,16,Ink,true,1,"Bahnschrift");
                }
                Rule(Line,102,516,780);
                if(pages>1)
                {
                    if(page>0) Button("prev","PREV",102,528,80,37);
                    if(page+1<pages) Button("next","NEXT",802,528,80,37);
                    TextAt((page+1)+"   /   "+pages,492,546,13,Sub,true,0);
                }
            }
        }
        void Tab(string id,string label,int x,int width,bool active)
        {
            hits[id]=new RectangleF(x,149,width,45);
            TextAt(label,x,174,14,active || hover==id?Ink:Sub,true);
            if(active) Rule(Ink,x,194,width,2);
        }
    }
}
