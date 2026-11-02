using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_room_demand
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        var events=new List<(long time,int change)>();foreach(var x in d.EnumerateArray()){events.Add((x[0].GetInt64(),1));events.Add((x[1].GetInt64(),-1));}int cur=0,best=0;foreach(var e in events.OrderBy(x=>x.time).ThenBy(x=>x.change)){cur+=e.change;best=Math.Max(best,cur);}return best;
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
