import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day11 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        // Part 1: number of stones after 25 blinks
        const numBlinks1 = 25;
        // Part 2: number of stones after 75 blinks
        const numBlinks2 = 75;

        // Keep track of the number of stones of each value
        let stones = new Counter<number>();
        for (const s of (await this.readFile(input)).split(' ')) {
            stones.add(parseInt(s), 1);
        }

        for (let i = 0; i < numBlinks2 + 1; i++) {
            // Print answer
            if (i == numBlinks1) {
                this.logLine(`Total number of stones after ${numBlinks1} blinks: ${stones.total()} (${stones.size} types)`);
            }
            else if (i == numBlinks2) {
                this.logLine(`Total number of stones after ${numBlinks2} blinks: ${stones.total()} (${stones.size} types)`);
                break;
            }

            const newStones = new Counter<number>();
            for (const s of stones.keys()) {
                const count = stones.get(s);

                // 0 becomes 1
                if (s === 0) {
                    newStones.add(1, count);
                    continue;
                }

                // Even number of digits: split in half
                const ss = s.toString();
                if (ss.length % 2 === 0) {
                    newStones.add(parseInt(ss.substring(0, ss.length / 2)), count);
                    newStones.add(parseInt(ss.substring(ss.length / 2)), count);
                    continue;
                }

                // Otherwise, multiply by 2024
                newStones.add(2024 * s, count);
            }

            stones = newStones;
			if (this.cancelling) { return 'Cancelled'; }
        }
    }
};

class Counter<T> extends Map<T, number> {
    get(key: T): number {
        return super.get(key) ?? 0;
    }

    add(key: T, value: number) {
        this.set(key, this.get(key) + value);
    }

    total(): number {
        let t = 0;
        for (const v of this.values()) {
            t += v;
        }
        return t;
    }
}