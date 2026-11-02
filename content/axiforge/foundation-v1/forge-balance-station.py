import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    total=sum(d); left=0
    for i,x in enumerate(d):
        if left==total-left-x: return i
        left+=x
    return -1

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
