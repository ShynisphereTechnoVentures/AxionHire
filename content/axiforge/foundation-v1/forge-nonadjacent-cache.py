import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    a=b=0
    for x in d: a,b=b,max(b,a+x)
    return b

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
