import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    lo=0; hi=d+1
    while lo+1<hi:
        mid=(lo+hi)//2
        if mid*mid<=d: lo=mid
        else: hi=mid
    return lo

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
