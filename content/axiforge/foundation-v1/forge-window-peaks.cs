using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_window_peaks
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        var a=A(d.GetProperty("a"));int k=(int)N(d,"k");var q=new LinkedList<int>();var result=new List<long>();for(int i=0;i<a.Length;i++){while(q.Count>0&&q.First.Value<=i-k)q.RemoveFirst();while(q.Count>0&&a[q.Last.Value]<=a[i])q.RemoveLast();q.AddLast(i);if(i>=k-1)result.Add(a[q.First.Value]);}return result;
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
