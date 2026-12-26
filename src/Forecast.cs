using System;
using System.Threading;

namespace Game2048
{
    public struct Forecast
    {
        public readonly int Ai, Percent;
        public Forecast(int ai,int percent) {Ai=ai;Percent=percent;}

        // Hand-designed continuation prior at the search horizon. This is
        // an estimate, not an empirically calibrated probability. True wins
        // and dead ends override it. MAX chooses by utility alone.
        internal static double LeafOdds(double utility,int blanks,double progress)
        {
            double pressure=Math.Max(0,1600000-utility-150000*progress);
            double safety=blanks*.52+progress*1.8-pressure/95000-.95;
            return .5+.49*safety/(1+Math.Abs(safety));
        }
        public static Forecast Estimate(ulong board,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if(Board.Won(board)) return new Forecast(-1,100);
            if(Board.Stuck(board)) return new Forecast(-1,0);
            return Solver.Estimate(board,token);
        }
    }
}
