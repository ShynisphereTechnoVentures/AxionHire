using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_fewest_hops
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        int n=(int)N(d,"n"),start=(int)N(d,"start"),end=(int)N(d,"end");var adj=Graph(d,n);var dist=Enumerable.Repeat(-1,n).ToArray();dist[start]=0;var q=new Queue<int>();q.Enqueue(start);while(q.Count>0){int u=q.Dequeue();if(u==end)return dist[u];foreach(int v in adj[u])if(dist[v]<0){dist[v]=dist[u]+1;q.Enqueue(v);}}return -1;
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
