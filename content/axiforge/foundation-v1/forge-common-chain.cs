using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_common_chain
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        string a=d[0].GetString(),b=d[1].GetString();var prev=new int[b.Length+1];foreach(char x in a){var cur=new int[b.Length+1];for(int j=0;j<b.Length;j++)cur[j+1]=x==b[j]?prev[j]+1:Math.Max(prev[j+1],cur[j]);prev=cur;}return prev[b.Length];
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
