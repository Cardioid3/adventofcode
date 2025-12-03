import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day13 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        // Part 1: total tokens spent to win possible prizes
        let totalTokens1 = 0;
        // Part 2: total tokens spent to win possible prizes with bigger coordinates
        let totalTokens2 = 0;

        // Parse machines
        const btnAPtn = new RegExp(/^Button A: X\+(\d+), Y\+(\d+)$/);
        const btnBPtn = new RegExp(/^Button B: X\+(\d+), Y\+(\d+)$/);
        const prizePtn = new RegExp(/^Prize: X=(\d+), Y=(\d+)$/);

        const lineIt = this.lineIterator(input);
        let line: string;
        let m: RegExpMatchArray;
        let i = 1;
        while ((line = await lineIt.next()) != null) {
            // Four lines per machine: A button, B button, prize, empty line
            if ((m = btnAPtn.exec(line)) == null) {
                return `Failed match for button A: ${line}`;
            }
            const ax = parseInt(m[1]), ay = parseInt(m[2]);
            if ((line = await lineIt.next()) == null
                || (m = btnBPtn.exec(line)) == null) {
                return `Failed match for button B: ${line}`;
            }
            const bx = parseInt(m[1]), by = parseInt(m[2]);
            if ((line = await lineIt.next()) == null
                || (m = prizePtn.exec(line)) == null) {
                return `Failed match for prize: ${line}`;
            }
            const px = parseInt(m[1]), py = parseInt(m[2]);
            if ((line = await lineIt.next() ?? '').length > 0) {
                return 'Expected empty line'
            }

            // Find number of tokens required to win machine
            const tokens1 = this.useMachine(ax, ay, bx, by, px, py);
            const tokens2 = this.useMachine(ax, ay, bx, by, px + 10000000000000, py + 10000000000000);
            this.logLine(`Machine ${i}: [1] `
                + (tokens1 > 0 ? `win for ${tokens1} tokens` : 'unwinnable') + ' / [2] '
                + (tokens2 > 0 ? `win for ${tokens2} tokens` : 'unwinnable'));
            totalTokens1 += tokens1;
            totalTokens2 += tokens2;

            i++;
            if (this.cancelling) { return 'Cancelled'; }
        }

        this.logLine();
        this.logLine(`Total tokens spent: [1] ${totalTokens1} / [2] ${totalTokens2}`);
    }

    useMachine(ax: number, ay: number, bx: number, by: number, px: number, py: number): number {
        // Machine is winnable if the solutions of these two linear
        // equations for the number of presses A and B are integers:
        // A * ax + B * bx = px
        // A * ay + B * by = py
        // Solutions:
        // A = (py / by - px / bx) / (ay / by - ax / bx)
        // B = (py / ay - px / ax) / (by / ay - bx / ax)
        // or equivalently (to avoid floating point problems):
        const a = (py * bx - px * by) / (ay * bx - ax * by);
        const b = (py * ax - px * ay) / (by * ax - bx * ay);

        if (Number.isInteger(a) && Number.isInteger(b))
            return 3 * a + b;
        return 0;
    }
};