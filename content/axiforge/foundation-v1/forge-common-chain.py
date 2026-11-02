import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    a,b=d; prev=[0]*(len(b)+1)
    for x in a:
        cur=[0]
        for j,y in enumerate(b): cur.append(prev[j]+1 if x==y else max(prev[j+1],cur[-1]))
        prev=cur
    return prev[-1]

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
