check() { exp="$1"; shift; got=$(node lcs.js "$@"); [ "$got" = "$exp" ] && echo ok || echo "FAIL: $* -> '$got' (expected '$exp')"; }
check ""
check BCD ABCDEFZ WBCDXYZ
check ABC ABCDEFGH ABCDEFG ABCEDF ABCED
check ABCDE ABCDEFGH ABCDEFG ABCDEF ABCDE
check BC ABCDEFGH ABCDEFG ABCDEF ABCDE EDCBCA
check BCD ABCDEFGH ABCDEFG AxBCDEF ABCDxE EDCBCAABCD
check ABC ABCde ABCDE
check "" ABCDEFGH 1234
check ABCDEFGH ABCDEFGH
check EFGH ABCQEFDEFGHIJ BCXEFGYZBCDEWEFGHU