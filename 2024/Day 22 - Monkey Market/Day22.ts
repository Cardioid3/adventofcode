import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";
import { Counter } from "../modules/GlobalHelpers";

export default class Day22 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        // Part 1: sum of 2000th seeded pseudorandom number
        let secretSum = 0;
        const secret = new Secret();

        // Part 2: diff sequence that gets the most bananas
        const sequenceProfits = new Counter<number>();

        let i = 0;
        for await (const line of this.readLines(input)) {
            if (++i % 100 === 0) {
                this.logLine(`Buyer ${i}...`);
                await this.wait(1);
                if (this.cancelling) { return 'Cancelled'; }
            }

            // Calculate 2000 secret numbers
            const initial = parseInt(line);
            secret.reset(initial);
            for (let i = 0; i < 2000; i++) {
                secret.next();
            }
            secretSum += secret.s;

            // Add the selling prices to the total profits
            for (const [seq, price] of secret.prices) {
                sequenceProfits.add(seq, price);
            }
        }

        this.logLine(`Sum of final secrets: ${secretSum}`);
        this.logLine();

        // Find the best diff sequences
        const bestSeqs = [...sequenceProfits].sort((a, b) => -a[1] + b[1]);
        this.logLine('Most profitable sequences:');
        for (let i = 0; i < 5; i++) {
            const [seq, count] = bestSeqs[i];
            this.logLine(`- ${diffsToString(seq)} (${count} bananas)`);
        }

        this.logLine(`Maximum banana profits: ${bestSeqs[0][1]}`);
    }
};

class Secret {
    s = 0;
    private ones = 0;
    private iters = 0;
    // The last four differences between ones digits as a 20-bit number
    private lastDiffs: number = 0;
    // The ones digit after the first occurrence of each set of diffs
    prices = new Map<number, number>();

    reset(initialS: number) {
        this.s = initialS;
        this.ones = initialS % 10;
        this.iters = 0;
        this.lastDiffs = 0;
        this.prices.clear();
    }

    next() {
        this.iters++;
        // Avoid overflow by truncating s before
        // left shifting so that the result is 24 bits
        this.s ^= (this.s & 0x3FFFF) << 6;
        this.s ^= this.s >> 5;
        this.s ^= (this.s & 0x1FFF) << 11;

        // Add the digit diff to lastDiffs as a signed 5-bit int
        let diff = -this.ones;
        this.ones = this.s % 10;
        diff += this.ones;
        this.lastDiffs = (this.lastDiffs & 0x7FFF) << 5 | (diff & 0xF);
        if (diff < 0) { this.lastDiffs |= 0x10; }

        // Store the price (ones digit) for this set of four diffs
        if (this.iters >= 4 && !this.prices.has(this.lastDiffs)) {
            this.prices.set(this.lastDiffs, this.ones);
        }
    }
}

function diffsToString(seq: number): string {
    let diffs: number[] = [];
    // Take each set of five bits and parse it
    for (let i = 0; i < 4; i++) {
        let d = seq & 0xF;
        if (seq & 0x10) { d -= 16; }
        seq >>= 5;
        diffs.push(d);
    }
    return diffs.reverse().join(',');
}