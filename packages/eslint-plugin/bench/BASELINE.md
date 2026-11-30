# Rule performance baseline (2026-11-30, 8 rules)

Node v22.23.5, 3 timed run(s) per case after one warm-up, medians. Times are totals for the whole repository. Measured in a Linux container; the last four rows are real DDD projects. Re-run with `npm run bench` and compare.

| Case                             | Files |  Lines | Wall (ms) | Parse (ms) | Rules (ms) | Rules ms / file | Rules ms / 1k lines | Reports |
| -------------------------------- | ----: | -----: | --------: | ---------: | ---------: | --------------: | ------------------: | ------: |
| generated 100 files x 80 lines   |   100 |   8100 |       306 |        218 |       12.7 |           0.127 |               1.562 |       0 |
| generated 1000 files x 80 lines  |  1000 |  81000 |      2382 |       1643 |       93.6 |           0.094 |               1.155 |       0 |
| generated 5000 files x 80 lines  |  5000 | 405000 |     12722 |       8853 |      461.7 |           0.092 |               1.140 |       0 |
| generated 1000 files x 400 lines |  1000 | 401000 |      9107 |       7068 |      112.5 |           0.113 |               0.281 |       0 |
| real service A (auth)            |    86 |   4910 |       214 |        154 |        7.3 |           0.084 |               1.477 |      30 |
| real service B (users)           |    62 |   2886 |       150 |        102 |        6.3 |           0.102 |               2.188 |      32 |
| real service C (audit)           |    53 |   2612 |       155 |        109 |        5.9 |           0.111 |               2.253 |      21 |
| real app D (Obsidian plugin)     |    51 |   4744 |       277 |        196 |        6.6 |           0.129 |               1.384 |      15 |

## Time per rule (ms)

| Case                             | allowed-layer-subfolders | depend-on-ports | file-in-correct-layer | layer-imports | no-framework-in-domain | no-layer-barrels | ports-types-only | service-implements-port |
| -------------------------------- | -----------------------: | --------------: | --------------------: | ------------: | ---------------------: | ---------------: | ---------------: | ----------------------: |
| generated 100 files x 80 lines   |                     2.94 |            3.32 |                  0.42 |          2.73 |                   0.76 |             0.23 |             0.96 |                    0.90 |
| generated 1000 files x 80 lines  |                    19.56 |           23.41 |                  5.85 |         21.96 |                   5.59 |             1.81 |             6.93 |                    7.21 |
| generated 5000 files x 80 lines  |                   118.24 |          101.54 |                 13.64 |         97.50 |                  25.29 |            13.73 |            35.46 |                   39.84 |
| generated 1000 files x 400 lines |                    46.87 |           20.60 |                  2.82 |         19.25 |                   4.43 |             1.79 |             6.97 |                    7.93 |
| real service A (auth)            |                     2.28 |            1.51 |                  0.29 |          1.53 |                   0.41 |             0.17 |             0.47 |                    0.59 |
| real service B (users)           |                     1.97 |            1.21 |                  0.29 |          1.34 |                   0.30 |             0.10 |             0.36 |                    0.42 |
| real service C (audit)           |                     1.95 |            1.25 |                  0.24 |          1.14 |                   0.27 |             0.11 |             0.43 |                    0.38 |
| real app D (Obsidian plugin)     |                     2.31 |            1.16 |                  0.36 |          1.47 |                   0.27 |             0.11 |             0.33 |                    0.42 |
