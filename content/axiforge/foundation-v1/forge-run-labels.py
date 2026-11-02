import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    out=[]
    for c in d:
        if out and out[-1][0]==c: out[-1][1]+=1
        else: out.append([c,1])
    return out

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
