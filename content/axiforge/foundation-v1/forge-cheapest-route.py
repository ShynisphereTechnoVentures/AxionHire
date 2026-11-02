import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    adj=[[] for _ in range(d["n"])]
    for u,v,w in d["edges"]: adj[u].append((v,w))
    dist=[math.inf]*d["n"]; dist[d["start"]]=0; q=[(0,d["start"])]
    while q:
        cost,u=heapq.heappop(q)
        if cost!=dist[u]: continue
        for v,w in adj[u]:
            if cost+w<dist[v]: dist[v]=cost+w; heapq.heappush(q,(cost+w,v))
    return dist[d["end"]] if dist[d["end"]]!=math.inf else -1

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
