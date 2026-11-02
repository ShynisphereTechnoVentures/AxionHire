import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    p=list(range(d["n"])); count=d["n"]
    def find(x):
        while p[x]!=x: p[x]=p[p[x]]; x=p[x]
        return x
    for u,v in d["edges"]:
        a,b=find(u),find(v)
        if a!=b: p[a]=b; count-=1
    return count

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
