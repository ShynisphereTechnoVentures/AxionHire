import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    return sum(c.lower() in "aeiou" for c in d)

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
