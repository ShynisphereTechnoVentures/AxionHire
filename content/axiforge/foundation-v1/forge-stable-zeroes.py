import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    v=[x for x in d if x!=0]
    return v+[0]*(len(d)-len(v))

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
