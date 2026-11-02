using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_island_patches
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        var g=d.EnumerateArray().Select(A).ToArray();int h=g.Length,w=g[0].Length,count=0;var seen=new bool[h,w];int[] dr={-1,1,0,0},dc={0,0,-1,1};for(int r=0;r<h;r++)for(int c=0;c<w;c++){if(g[r][c]==0||seen[r,c])continue;count++;var q=new Queue<(int r,int c)>();q.Enqueue((r,c));seen[r,c]=true;while(q.Count>0){var u=q.Dequeue();for(int k=0;k<4;k++){int x=u.r+dr[k],y=u.c+dc[k];if(x>=0&&x<h&&y>=0&&y<w&&g[x][y]==1&&!seen[x,y]){seen[x,y]=true;q.Enqueue((x,y));}}}}return count;
    }
    private static long[] A(JsonElement d) => d.EnumerateArray().Select(x=>x.GetInt64()).ToArray();
    private static long N(JsonElement d, string key) => d.GetProperty(key).GetInt64();
    private static long Get(Dictionary<long,long> values, long key) => values.TryGetValue(key, out long value) ? value : 0;
    private static List<int>[] Graph(JsonElement d, int n, bool directed=false)
    {
        var adj=Enumerable.Range(0,n).Select(_=>new List<int>()).ToArray();
        foreach(var e in d.GetProperty("edges").EnumerateArray())
        {
            int u=e[0].GetInt32(),v=e[1].GetInt32();
            adj[u].Add(v); if(!directed)adj[v].Add(u);
        }
        return adj;
    }
}
