import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day7 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        const linePtn = new RegExp(/^(\d+): (\d+(?: \d+)*)$/);

        // Part 1: find equations that work when filling in '*' and '+' operators
        let totalResult1 = 0;
        // Part 2: same, including concatenation ('||')
        let totalResult2 = 0;

        for await (const line of this.readLines(input)) {
            const m = line.match(linePtn);
            if (m == null) {
                this.logError(`Failed match: ${line}`);
                continue;
            }

            const result = parseInt(m[1]);
            const operands = m[2].split(' ').map(n => parseInt(n));
            const operators: string[] = []; // filled in while checking
            if (this.checkEquation(result, operands, operators, false)) {
                totalResult1 += result;
                totalResult2 += result;
                this.printEquation(result, operands, operators);
            } else if (this.checkEquation(result, operands, operators, true)) {
                totalResult2 += result;
                this.printEquation(result, operands, operators);
            } else {
                this.logLine(`${result}: no solution`);
            }

			if (this.cancelling) { return 'Cancelled'; }
        }

        this.logLine();
        this.logLine(`Total calibration result without concat: ${totalResult1}`);
        this.logLine(`Total calibration result with concat: ${totalResult2}`);
    }

    checkEquation(result: number, operands: number[], operators: string[], concat: boolean, depth: number = 1 ): boolean {
        // Work backwards & recursively check the last operand
        if (depth == operands.length) {
            return operands[0] == result;
        }
        const op = operands[operands.length - depth];
        // Divide
        let prevRes = result / op;
        if (Number.isInteger(prevRes) && this.checkEquation(prevRes, operands, operators, concat, depth + 1)) {
            operators[operands.length - depth - 1] = '*';
            return true;
        }
        // Subtract
        prevRes = result - op;
        if (prevRes > 0 && this.checkEquation(prevRes, operands, operators, concat, depth + 1)) {
            operators[operands.length - depth - 1] = '+';
            return true;
        }
        // Remove suffix (reverse concat)
        if (concat) {
            // Find next power of 10 and use remainder to check final digits
            const pow10 = Math.pow(10, Math.floor(Math.log10(op)) + 1);
            if (result % pow10 == op && this.checkEquation(Math.floor(result / pow10), operands, operators, concat, depth + 1)) {
                operators[operands.length - depth - 1] = '||';
                return true;
            }
        }
        return false;
    }

    printEquation(result: number, operands: number[], operators: string[]) {
        const expr = operands.map((n, i) => `${n} ${operators[i] || ''}`).join(' ');
        this.logLine(`${result} = ${expr}`);
    }
};