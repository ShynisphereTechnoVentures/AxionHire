import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    out=[1]*len(d); p=1
    for i,x in enumerate(d): out[i]=p; p*=x
    p=1
    for i in range(len(d)-1,-1,-1): out[i]*=p; p*=d[i]
    return out

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
