using System;
using System.Collections.Generic;
using System.Threading.Tasks;

// Keep the order of the input grid even when workers finish out of order.
public static class PolicySearch {
    public static TResult[] Evaluate<T,TResult>(IList<T> grid,Func<T,TResult> run){
        if(grid.Count==0)throw new ArgumentException("Empty policy grid");
        var results=new TResult[grid.Count];
        Parallel.For(0,grid.Count,new ParallelOptions{MaxDegreeOfParallelism=3},i=>results[i]=run(grid[i]));
        return results;
    }
    public static int Best<T>(T[] results,Func<T,int> score){
        int winner=0;
        for(int i=1;i<results.Length;i++)if(score(results[i])>score(results[winner]))winner=i;
        return winner;
    }
}
