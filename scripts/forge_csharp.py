"""C# reference bodies for the original foundation library; never student code."""
BODIES = {
'delivery-total': 'return A(d).Sum();',
'peak-count': 'var a=A(d); if(a.Length==0)return 0;long maximum=a.Max();return a.Count(x=>x==maximum);',
'runner-up': 'var a=A(d).Distinct().OrderBy(x=>x).ToArray(); return a.Length<2 ? (object)null : a[a.Length-2];',
'parcel-rotation': 'var a=A(d.GetProperty("a")); if(a.Length==0)return a; int k=(int)(N(d,"k")%a.Length); return a.Skip(a.Length-k).Concat(a.Take(a.Length-k)).ToArray();',
'stable-zeroes': 'var a=A(d); return a.Where(x=>x!=0).Concat(a.Where(x=>x==0)).ToArray();',
'range-ledger': 'var a=A(d.GetProperty("a")); var p=new long[a.Length+1]; for(int i=0;i<a.Length;i++)p[i+1]=p[i]+a[i]; return d.GetProperty("queries").EnumerateArray().Select(q=>p[q[1].GetInt32()+1]-p[q[0].GetInt32()]).ToArray();',
'balance-station': 'var a=A(d); long total=a.Sum(),left=0; for(int i=0;i<a.Length;i++){if(left==total-left-a[i])return i;left+=a[i];}return -1;',
'missing-label': 'var a=A(d); long n=a.Length; return n*(n+1)/2-a.Sum();',
'first-repeat': 'var seen=new HashSet<long>(); foreach(long x in A(d))if(!seen.Add(x))return x;return null;',
'frequency-board': 'return A(d).GroupBy(x=>x).OrderBy(g=>g.Key).Select(g=>new long[]{g.Key,g.LongCount()}).ToArray();',
'mirror-label': 'string s=d.GetString(); return s.SequenceEqual(s.Reverse());',
'vowel-meter': 'return d.GetString().Count(c=>"aeiou".Contains(char.ToLowerInvariant(c)));',
'run-labels': 'string s=d.GetString(); var result=new List<object[]>(); for(int i=0;i<s.Length;){int j=i+1;while(j<s.Length&&s[j]==s[i])j++;result.Add(new object[]{s[i].ToString(),j-i});i=j;}return result;',
'anagram-crates': 'var counts=new Dictionary<char,int>();foreach(char c in d[0].GetString())counts[c]=counts.GetValueOrDefault(c)+1;foreach(char c in d[1].GetString())counts[c]=counts.GetValueOrDefault(c)-1;return counts.Values.All(x=>x==0);',
'unique-beacon': 'string s=d.GetString();var counts=s.GroupBy(c=>c).ToDictionary(g=>g.Key,g=>g.Count());for(int i=0;i<s.Length;i++)if(counts[s[i]]==1)return i;return -1;',
'shared-prefix': 'var words=d.EnumerateArray().Select(x=>x.GetString()).ToArray();if(words.Length==0)return "";int n=words.Min(x=>x.Length),i=0;while(i<n&&words.All(w=>w[i]==words[0][i]))i++;return words[0].Substring(0,i);',
'bracket-dock': 'var stack=new Stack<char>();foreach(char c in d.GetString()){int i="([{".IndexOf(c);if(i>=0)stack.Push(c);else {int j=")]}".IndexOf(c);if(j<0||stack.Count==0||stack.Pop()!="([{"[j])return false;}}return stack.Count==0;',
'next-taller': 'var a=A(d);var result=new long[a.Length];var stack=new Stack<long>();for(int i=a.Length-1;i>=0;i--){while(stack.Count>0&&stack.Peek()<=a[i])stack.Pop();result[i]=stack.Count>0?stack.Peek():-1;stack.Push(a[i]);}return result;',
'merge-queues': 'var a=A(d[0]);var b=A(d[1]);var result=new List<long>();int i=0,j=0;while(i<a.Length&&j<b.Length){if(a[i]<=b[j])result.Add(a[i++]);else result.Add(b[j++]);}return result.Concat(a.Skip(i)).Concat(b.Skip(j)).ToArray();',
'target-pairs': 'var counts=new Dictionary<long,long>();long result=0,target=N(d,"target");foreach(long x in A(d.GetProperty("a"))){result+=Get(counts,target-x);counts[x]=Get(counts,x)+1;}return result;',
'lower-shelf': 'var a=A(d.GetProperty("a"));long target=N(d,"target");int l=0,r=a.Length;while(l<r){int m=l+(r-l)/2;if(a[m]<target)l=m+1;else r=m;}return l;',
'integer-root': 'long n=d.GetInt64(),l=0,r=Math.Min(n,1000000)+1;while(l+1<r){long m=l+(r-l)/2;if(m*m<=n)l=m;else r=m;}return l;',
'window-revenue': 'var a=A(d.GetProperty("a"));int k=(int)N(d,"k");long sum=a.Take(k).Sum(),best=sum;for(int i=k;i<a.Length;i++){sum+=a[i]-a[i-k];best=Math.Max(best,sum);}return best;',
'distinct-window': 'var a=A(d.GetProperty("a"));int k=(int)N(d,"k");var counts=new Dictionary<long,long>();var result=new List<int>();for(int i=0;i<a.Length;i++){counts[a[i]]=Get(counts,a[i])+1;if(i>=k){if(--counts[a[i-k]]==0)counts.Remove(a[i-k]);}if(i>=k-1)result.Add(counts.Count);}return result;',
'unique-stretch': 'string s=d.GetString();var last=new Dictionary<char,int>();int left=0,best=0;for(int i=0;i<s.Length;i++){if(last.TryGetValue(s[i],out int previous))left=Math.Max(left,previous+1);last[s[i]]=i;best=Math.Max(best,i-left+1);}return best;',
'shortest-cargo': 'var a=A(d.GetProperty("a"));long target=N(d,"target"),sum=0;int left=0,best=a.Length+1;for(int r=0;r<a.Length;r++){sum+=a[r];while(sum>=target){best=Math.Min(best,r-left+1);sum-=a[left++];}}return best<=a.Length?best:0;',
'best-streak': 'var a=A(d);long best=a[0],cur=a[0];foreach(long x in a.Skip(1)){cur=Math.Max(x,cur+x);best=Math.Max(best,cur);}return best;',
'target-segments': 'var counts=new Dictionary<long,long>{{0,1}};long sum=0,result=0,target=N(d,"target");foreach(long x in A(d.GetProperty("a"))){sum+=x;result+=Get(counts,sum-target);counts[sum]=Get(counts,sum)+1;}return result;',
'booking-union': 'var result=new List<long[]>();foreach(var x in d.EnumerateArray().Select(A).OrderBy(x=>x[0])){if(result.Count>0&&x[0]<=result[result.Count-1][1])result[result.Count-1][1]=Math.Max(result[result.Count-1][1],x[1]);else result.Add(new[]{x[0],x[1]});}return result;',
'meeting-pick': 'long? end=null;int count=0;foreach(var x in d.EnumerateArray().Select(A).OrderBy(x=>x[1]))if(end==null||x[0]>=end.Value){count++;end=x[1];}return count;',
'room-demand': 'var events=new List<(long time,int change)>();foreach(var x in d.EnumerateArray()){events.Add((x[0].GetInt64(),1));events.Add((x[1].GetInt64(),-1));}int cur=0,best=0;foreach(var e in events.OrderBy(x=>x.time).ThenBy(x=>x.change)){cur+=e.change;best=Math.Max(best,cur);}return best;',
'stair-routes': 'long a=1,b=1;for(int i=0;i<d.GetInt32();i++){long next=a+b;a=b;b=next;}return a;',
'nonadjacent-cache': 'long a=0,b=0;foreach(long x in A(d)){long next=Math.Max(b,a+x);a=b;b=next;}return b;',
'coin-minimum': 'int n=(int)N(d,"amount");var coins=A(d.GetProperty("coins"));var dp=Enumerable.Repeat(n+1,n+1).ToArray();dp[0]=0;for(int x=1;x<=n;x++)foreach(long c in coins)if(c<=x)dp[x]=Math.Min(dp[x],1+dp[x-(int)c]);return dp[n]<=n?dp[n]:-1;',
'increasing-chain': 'var tails=new List<long>();foreach(long x in A(d)){int l=0,r=tails.Count;while(l<r){int m=(l+r)/2;if(tails[m]<x)l=m+1;else r=m;}if(l==tails.Count)tails.Add(x);else tails[l]=x;}return tails.Count;',
'common-chain': 'string a=d[0].GetString(),b=d[1].GetString();var prev=new int[b.Length+1];foreach(char x in a){var cur=new int[b.Length+1];for(int j=0;j<b.Length;j++)cur[j+1]=x==b[j]?prev[j]+1:Math.Max(prev[j+1],cur[j]);prev=cur;}return prev[b.Length];',
'edit-budget': 'string a=d[0].GetString(),b=d[1].GetString();var prev=Enumerable.Range(0,b.Length+1).ToArray();for(int i=1;i<=a.Length;i++){var cur=new int[b.Length+1];cur[0]=i;for(int j=1;j<=b.Length;j++)cur[j]=Math.Min(Math.Min(prev[j]+1,cur[j-1]+1),prev[j-1]+(a[i-1]==b[j-1]?0:1));prev=cur;}return prev[b.Length];',
'grid-routes': 'var rows=d.EnumerateArray().Select(A).ToArray();var dp=new long[rows[0].Length];dp[0]=1;foreach(var row in rows)for(int j=0;j<row.Length;j++){if(row[j]==1)dp[j]=0;else if(j>0)dp[j]+=dp[j-1];}return dp[dp.Length-1];',
'island-patches': 'var g=d.EnumerateArray().Select(A).ToArray();int h=g.Length,w=g[0].Length,count=0;var seen=new bool[h,w];int[] dr={-1,1,0,0},dc={0,0,-1,1};for(int r=0;r<h;r++)for(int c=0;c<w;c++){if(g[r][c]==0||seen[r,c])continue;count++;var q=new Queue<(int r,int c)>();q.Enqueue((r,c));seen[r,c]=true;while(q.Count>0){var u=q.Dequeue();for(int k=0;k<4;k++){int x=u.r+dr[k],y=u.c+dc[k];if(x>=0&&x<h&&y>=0&&y<w&&g[x][y]==1&&!seen[x,y]){seen[x,y]=true;q.Enqueue((x,y));}}}}return count;',
'network-components': 'int n=(int)N(d,"n"),count=n;var p=Enumerable.Range(0,n).ToArray();var rank=new int[n];int Find(int x){while(p[x]!=x){p[x]=p[p[x]];x=p[x];}return x;}foreach(var e in d.GetProperty("edges").EnumerateArray()){int a=Find(e[0].GetInt32()),b=Find(e[1].GetInt32());if(a==b)continue;if(rank[a]<rank[b])p[a]=b;else {p[b]=a;if(rank[a]==rank[b])rank[a]++;}count--;}return count;',
'fewest-hops': 'int n=(int)N(d,"n"),start=(int)N(d,"start"),end=(int)N(d,"end");var adj=Graph(d,n);var dist=Enumerable.Repeat(-1,n).ToArray();dist[start]=0;var q=new Queue<int>();q.Enqueue(start);while(q.Count>0){int u=q.Dequeue();if(u==end)return dist[u];foreach(int v in adj[u])if(dist[v]<0){dist[v]=dist[u]+1;q.Enqueue(v);}}return -1;',
'dependency-check': 'int n=(int)N(d,"n");var adj=Graph(d,n,true);var deg=new int[n];foreach(var row in adj)foreach(int v in row)deg[v]++;var q=new Queue<int>(Enumerable.Range(0,n).Where(i=>deg[i]==0));int count=0;while(q.Count>0){int u=q.Dequeue();count++;foreach(int v in adj[u])if(--deg[v]==0)q.Enqueue(v);}return count==n;',
'cheapest-route': 'int n=(int)N(d,"n"),start=(int)N(d,"start"),end=(int)N(d,"end");var adj=Enumerable.Range(0,n).Select(_=>new List<(int v,long w)>()).ToArray();foreach(var e in d.GetProperty("edges").EnumerateArray())adj[e[0].GetInt32()].Add((e[1].GetInt32(),e[2].GetInt64()));var dist=Enumerable.Repeat(long.MaxValue,n).ToArray();dist[start]=0;var q=new SortedSet<(long cost,int vertex)>();q.Add((0,start));while(q.Count>0){var u=q.Min;q.Remove(u);if(u.cost!=dist[u.vertex])continue;foreach(var edge in adj[u.vertex])if(u.cost+edge.w<dist[edge.v]){if(dist[edge.v]!=long.MaxValue)q.Remove((dist[edge.v],edge.v));dist[edge.v]=u.cost+edge.w;q.Add((dist[edge.v],edge.v));}}return dist[end]==long.MaxValue?-1:dist[end];',
'two-team-network': 'int n=(int)N(d,"n");var adj=Graph(d,n);var color=Enumerable.Repeat(-1,n).ToArray();for(int s=0;s<n;s++){if(color[s]>=0)continue;color[s]=0;var q=new Queue<int>();q.Enqueue(s);while(q.Count>0){int u=q.Dequeue();foreach(int v in adj[u]){if(color[v]<0){color[v]=1-color[u];q.Enqueue(v);}else if(color[v]==color[u])return false;}}}return true;',
'warehouse-rain': 'var a=A(d);int l=0,r=a.Length-1;long lm=0,rm=0,result=0;while(l<=r){if(lm<=rm){lm=Math.Max(lm,a[l]);result+=lm-a[l++];}else {rm=Math.Max(rm,a[r]);result+=rm-a[r--];}}return result;',
'rectangle-banner': 'var a=A(d).Concat(new long[]{0}).ToArray();var stack=new Stack<int>();long best=0;for(int i=0;i<a.Length;i++){while(stack.Count>0&&a[stack.Peek()]>a[i]){long h=a[stack.Pop()];int width=i-(stack.Count>0?stack.Peek()+1:0);best=Math.Max(best,h*width);}stack.Push(i);}return best;',
'window-peaks': 'var a=A(d.GetProperty("a"));int k=(int)N(d,"k");var q=new LinkedList<int>();var result=new List<long>();for(int i=0;i<a.Length;i++){while(q.Count>0&&q.First.Value<=i-k)q.RemoveFirst();while(q.Count>0&&a[q.Last.Value]<=a[i])q.RemoveLast();q.AddLast(i);if(i>=k-1)result.Add(a[q.First.Value]);}return result;',
'ranked-values': 'return A(d.GetProperty("a")).GroupBy(x=>x).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key).Take((int)N(d,"k")).Select(g=>g.Key).ToArray();',
'product-exclusion': 'var a=A(d);var result=new long[a.Length];long p=1;for(int i=0;i<a.Length;i++){result[i]=p;p*=a[i];}p=1;for(int i=a.Length-1;i>=0;i--){result[i]*=p;p*=a[i];}return result;',
'minimum-cover': 'string s=d.GetProperty("text").GetString(),t=d.GetProperty("need").GetString();if(t.Length==0)return "";var counts=new Dictionary<char,int>();foreach(char c in t)counts[c]=counts.GetValueOrDefault(c)+1;int missing=t.Length,left=0,bestStart=0,bestLength=int.MaxValue;for(int r=0;r<s.Length;r++){char c=s[r];if(counts.GetValueOrDefault(c)>0)missing--;counts[c]=counts.GetValueOrDefault(c)-1;while(missing==0){if(r-left+1<bestLength){bestStart=left;bestLength=r-left+1;}char first=s[left++];counts[first]++;if(counts[first]>0)missing++;}}return bestLength==int.MaxValue?"":s.Substring(bestStart,bestLength);'
}

HEADER = '''using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
'''
STARTER = HEADER + '''
public class Program
{
    public static void Main()
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }

    // Read data with GetProperty(), EnumerateArray(), GetInt64(), or GetString().
    // Return a number, bool, string, array, or null. The driver prints compact JSON.
    public static object Solve(JsonElement data)
    {
        throw new NotImplementedException("Write your solution here.");
    }
}
'''

def reference(slug):
    name = 'Reference_' + slug.replace('-', '_')
    body = BODIES[slug.removeprefix('forge-')]
    return HEADER + f'''
public class {name}
{{
    public static void Main()
    {{
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        Console.WriteLine(JsonSerializer.Serialize(Solve(input.RootElement)));
    }}
    public static object Solve(JsonElement d)
    {{
        {body}
    }}
    private static long[] A(JsonElement d) => d.EnumerateArray().Select(x=>x.GetInt64()).ToArray();
    private static long N(JsonElement d, string key) => d.GetProperty(key).GetInt64();
    private static long Get(Dictionary<long,long> values, long key) => values.TryGetValue(key, out long value) ? value : 0;
    private static List<int>[] Graph(JsonElement d, int n, bool directed=false)
    {{
        var adj=Enumerable.Range(0,n).Select(_=>new List<int>()).ToArray();
        foreach(var e in d.GetProperty("edges").EnumerateArray())
        {{
            int u=e[0].GetInt32(),v=e[1].GetInt32();
            adj[u].Add(v); if(!directed)adj[v].Add(u);
        }}
        return adj;
    }}
}}
'''
