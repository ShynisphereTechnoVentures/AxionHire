import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    c=Counter(d["a"])
    return sorted(c,key=lambda x:(-c[x],x))[:d["k"]]

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
