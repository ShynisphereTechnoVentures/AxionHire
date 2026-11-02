using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_coin_minimum
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        int n=(int)N(d,"amount");var coins=A(d.GetProperty("coins"));var dp=Enumerable.Repeat(n+1,n+1).ToArray();dp[0]=0;for(int x=1;x<=n;x++)foreach(long c in coins)if(c<=x)dp[x]=Math.Min(dp[x],1+dp[x-(int)c]);return dp[n]<=n?dp[n]:-1;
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
