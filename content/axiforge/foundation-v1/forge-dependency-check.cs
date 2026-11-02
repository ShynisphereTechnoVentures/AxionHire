using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_dependency_check
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        int n=(int)N(d,"n");var adj=Graph(d,n,true);var deg=new int[n];foreach(var row in adj)foreach(int v in row)deg[v]++;var q=new Queue<int>(Enumerable.Range(0,n).Where(i=>deg[i]==0));int count=0;while(q.Count>0){int u=q.Dequeue();count++;foreach(int v in adj[u])if(--deg[v]==0)q.Enqueue(v);}return count==n;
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
