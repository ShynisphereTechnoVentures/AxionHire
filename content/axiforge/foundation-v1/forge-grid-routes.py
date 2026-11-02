import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    w=len(d[0]); dp=[0]*w; dp[0]=1
    for row in d:
        for j,x in enumerate(row):
            if x: dp[j]=0
            elif j: dp[j]+=dp[j-1]
    return dp[-1]

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
