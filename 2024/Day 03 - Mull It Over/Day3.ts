import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day3 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        const text = await this.readFile(input);

        // Part 1: find and execute uncorrupted mul() instructions
        // Part 2: filter them based on earlier do()/don't() instructions
        const ptn = new RegExp(/(?:mul\((\d{1,3}),(\d{1,3})\)|do(n't)?\(\))/, 'g');
        let enabled = true;
        let sum1 = 0;
        let sum2 = 0;

        for (const m of text.matchAll(ptn)) {
            if (m[1]) {
                // Mul
                const prod = parseInt(m[1]) * parseInt(m[2]);
                sum1 += prod;
                if (enabled)
                    sum2 += prod;
            } else {
                // Do / Don't
                enabled = !m[3]
            }

            if (this.cancelling) { return 'Cancelled'; }
        }

        this.logLine(`Sum of mul() results: ${sum1}`);
        this.logLine(`Sum of enabled mul() results: ${sum2}`);
    }
};