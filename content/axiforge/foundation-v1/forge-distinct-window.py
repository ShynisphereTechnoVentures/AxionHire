import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    a=d["a"]; k=d["k"]; c=Counter(a[:k]); out=[len(c)]
    for i in range(k,len(a)):
        c[a[i-k]]-=1
        if c[a[i-k]]==0: del c[a[i-k]]
        c[a[i]]+=1; out.append(len(c))
    return out

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
