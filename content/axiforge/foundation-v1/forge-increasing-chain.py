import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    tails=[]
    for x in d:
        i=bisect_left(tails,x)
        if i==len(tails): tails.append(x)
        else: tails[i]=x
    return len(tails)

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
