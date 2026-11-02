import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    a=b=1
    for _ in range(d): a,b=b,a+b
    return a

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
