import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    n=d["amount"]; dp=[0]+[n+1]*n
    for x in range(1,n+1):
        for c in d["coins"]:
            if c<=x: dp[x]=min(dp[x],1+dp[x-c])
    return dp[n] if dp[n]<=n else -1

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
