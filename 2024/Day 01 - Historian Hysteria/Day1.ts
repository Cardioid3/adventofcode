import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day1 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        // Part 1: find sum of differences in sorted lists
        const list1: Array<number> = [];
        const list2: Array<number> = [];

        this.logLine("Parsing locations...");
        const linePtn = new RegExp("^(\\d+)\\s+(\\d+)$")
        for await (const line of this.readLines(input)) {
            const m = linePtn.exec(line);
            if (m === null) {
                this.logLine(`Match failed: "${line}"`, '--red');
                continue;
            }
            list1.push(parseInt(m[1]));
            list2.push(parseInt(m[2]));
        }

        this.logLine("Sorting locations...");
        list1.sort();
        list2.sort();
        if (this.cancelling) { return 'Cancelled'; }

        let totalDiff = 0;
        for (let i = 0; i < list1.length; i++) {
            totalDiff += Math.abs(list1[i] - list2[i]);
        }

        this.logLine("Total distance between IDs: " + totalDiff);
        if (this.cancelling) { return 'Cancelled'; }

        // Part 2: count occurrences of list1 entries in list2
        let similarity = 0;
        // Lists are already sorted, so traverse both in order
        let i2 = 0;
        for (let i1 = 0; i1 < list1.length; i1++) {
            const num = list1[i1];
            while (i2 < list2.length && list2[i2] < num) {
                i2++;
            }
            // Add the number, multiplied by how often it appears in list2
            while (i2 < list2.length && list2[i2] == num) {
                similarity += num;
                i2++;
            }

            if (i2 >= list2.length) {
                break;
            }
        }

        this.logLine("Total ID similarity: " + similarity);
    }
};