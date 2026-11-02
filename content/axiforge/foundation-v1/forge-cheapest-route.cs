using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_cheapest_route
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        int n=(int)N(d,"n"),start=(int)N(d,"start"),end=(int)N(d,"end");var adj=Enumerable.Range(0,n).Select(_=>new List<(int v,long w)>()).ToArray();foreach(var e in d.GetProperty("edges").EnumerateArray())adj[e[0].GetInt32()].Add((e[1].GetInt32(),e[2].GetInt64()));var dist=Enumerable.Repeat(long.MaxValue,n).ToArray();dist[start]=0;var q=new SortedSet<(long cost,int vertex)>();q.Add((0,start));while(q.Count>0){var u=q.Min;q.Remove(u);if(u.cost!=dist[u.vertex])continue;foreach(var edge in adj[u.vertex])if(u.cost+edge.w<dist[edge.v]){if(dist[edge.v]!=long.MaxValue)q.Remove((dist[edge.v],edge.v));dist[edge.v]=u.cost+edge.w;q.Add((dist[edge.v],edge.v));}}return dist[end]==long.MaxValue?-1:dist[end];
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
