using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

public class Reference_forge_minimum_cover
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }
    public static object Solve(JsonElement d)
    {
        string s=d.GetProperty("text").GetString(),t=d.GetProperty("need").GetString();if(t.Length==0)return "";var counts=new Dictionary<char,int>();foreach(char c in t)counts[c]=counts.GetValueOrDefault(c)+1;int missing=t.Length,left=0,bestStart=0,bestLength=int.MaxValue;for(int r=0;r<s.Length;r++){char c=s[r];if(counts.GetValueOrDefault(c)>0)missing--;counts[c]=counts.GetValueOrDefault(c)-1;while(missing==0){if(r-left+1<bestLength){bestStart=left;bestLength=r-left+1;}char first=s[left++];counts[first]++;if(counts[first]>0)missing++;}}return bestLength==int.MaxValue?"":s.Substring(bestStart,bestLength);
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
