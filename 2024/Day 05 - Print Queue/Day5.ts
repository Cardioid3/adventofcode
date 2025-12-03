import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day5 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        const lineIt = this.lineIterator(input);
        const orderPtn = new RegExp("^(\\d+)\\|(\\d+)$");

        // Part 1: sum middle page numbers of correctly ordered sequences
        let middleSum1 = 0;
        // Part 2: sum middle page numbers after ordering the incorrect sequences
        let middleSum2 = 0;

        // Group ordering pairs by their first number
        const orderings: { [page: number]: Set<number> } = [];
        let line: string;
        while ((line = await lineIt.next()) != null) {
            if (line == '')
                // Separator between ordering rules and update sequences
                break;

            const m = orderPtn.exec(line);
            if (!m) {
                this.logError(`Failed match on line: ${line}`);
            }
            const p1 = parseInt(m[1]), p2 = parseInt(m[2]);
            (orderings[p1] ??= new Set<number>).add(p2);

            if (this.cancelling) { return 'Cancelled'; }
        }

        // Iterate over update sequences
        while ((line = await lineIt.next()) != null) {
            let pages = line.split(',').map(p => {
                const n = Number(p);
                if (p.length == 0 || isNaN(n) || n % 1 != 0) {
                    this.logError(`Failed to parse number on line: ${line}`);
                }
                return n;
            });
            if (pages.length % 2 == 0) {
                this.logError(`Line with even number of pages: ${line}`);
            }

            let correct = true;
            let i = 0;
            while (i < pages.length) {
                const p = pages[i];
                // Check if any of the pages before i are supposed to be after it
                const pRules = orderings[p];
                if (pRules) {
                    for (let j = 0; j < i; j++) {
                        if (pRules.has(pages[j])) {
                            correct = false;
                            // Move page i before page j and recheck from there
                            moveItem(pages, i, j);
                            i = j;
                            break;
                        }
                    }
                }
                i++;
            }

            // Add middle to total for either part
            const middle = pages[(pages.length - 1) / 2];
            if (correct) {
                middleSum1 += middle;
            } else {
                middleSum2 += middle;
            }

            if (this.cancelling) { return 'Cancelled'; }
        }

        this.logLine(`Sum of middle pages of correct updates: ${middleSum1}`);
        this.logLine(`Sum of middle pages of incorrect updates: ${middleSum2}`);
    }
};

function moveItem<T>(arr: Array<T>, from: number, to: number) {
    let item = arr[from];
    let dir = Math.sign(to - from);
    while (from != to) {
        arr[from] = arr[from + dir];
        from += dir;
    }
    arr[from] = item;
}