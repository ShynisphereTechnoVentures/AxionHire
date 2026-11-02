using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_two_team_network
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        int n=(int)N(d,"n");var adj=Graph(d,n);var color=Enumerable.Repeat(-1,n).ToArray();for(int s=0;s<n;s++){if(color[s]>=0)continue;color[s]=0;var q=new Queue<int>();q.Enqueue(s);while(q.Count>0){int u=q.Dequeue();foreach(int v in adj[u]){if(color[v]<0){color[v]=1-color[u];q.Enqueue(v);}else if(color[v]==color[u])return false;}}}return true;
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
