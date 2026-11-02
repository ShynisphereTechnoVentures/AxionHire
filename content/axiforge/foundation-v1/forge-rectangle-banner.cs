using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_rectangle_banner
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        var a=A(d).Concat(new long[]{0}).ToArray();var stack=new Stack<int>();long best=0;for(int i=0;i<a.Length;i++){while(stack.Count>0&&a[stack.Peek()]>a[i]){long h=a[stack.Pop()];int width=i-(stack.Count>0?stack.Peek()+1:0);best=Math.Max(best,h*width);}stack.Push(i);}return best;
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
