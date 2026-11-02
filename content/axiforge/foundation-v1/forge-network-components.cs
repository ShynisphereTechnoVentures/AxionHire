using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_network_components
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        int n=(int)N(d,"n"),count=n;var p=Enumerable.Range(0,n).ToArray();var rank=new int[n];int Find(int x){while(p[x]!=x){p[x]=p[p[x]];x=p[x];}return x;}foreach(var e in d.GetProperty("edges").EnumerateArray()){int a=Find(e[0].GetInt32()),b=Find(e[1].GetInt32());if(a==b)continue;if(rank[a]<rank[b])p[a]=b;else {p[b]=a;if(rank[a]==rank[b])rank[a]++;}count--;}return count;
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
