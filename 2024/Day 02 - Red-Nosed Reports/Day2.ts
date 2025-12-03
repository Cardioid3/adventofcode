import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day2 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        // Part 1: number of safe reports
        // (strictly monotonic sequences with no differences greater than 3)
        const maxIncrease = 3;
        let numSafe1 = 0;

        // Part 2: number of safe reports allowing one number to be removed
        let numSafe2 = 0;

        for await (const line of this.readLines(input)) {
            const nums = line.split(/\s+/).map(n => parseInt(n));

            const errorPos = this.findError(nums, maxIncrease);
            if (errorPos == 0) {
                // Safe as is
                numSafe1++;
                numSafe2++;
            } else if (this.tryDampen(nums, errorPos, maxIncrease) == 0) {
                // Safe after removing an element
                numSafe2++;
            }
            if (this.cancelling) { return 'Cancelled'; }
        }

        this.logLine(`Number of safe reports: ${numSafe1}`);
        this.logLine(`Number of safe reports with dampener: ${numSafe2}`);
    }

    private pairSafe(num1: number, num2: number, dir: number, maxIncrease: number): boolean {
        const diffSign = Math.sign(num2 - num1);
        if (diffSign == 0)
            return false;
        if (dir != 0 && dir != diffSign)
            return false;
        return Math.abs(num2 - num1) <= maxIncrease;
    }

    private findError(nums: Array<number>, maxIncrease: number): number {
        let dir = 0;
        for (let i = 1; i < nums.length; i++) {
            if (!this.pairSafe(nums[i - 1], nums[i], dir, maxIncrease)) {
                return i;
            }
            if (dir == 0) {
                dir = Math.sign(nums[i] - nums[i - 1]);
            }
        }
        return 0;
    }

    private tryDampen(nums: Array<number>, errorPos: number, maxIncrease: number): number {
        // Check the first three elements explicitly to make sure the direction is right
        if (errorPos <= 2) {
            if (!this.findError(nums.slice(1), maxIncrease))
                return 0;
            if (!this.findError(removeElement(nums, 1), maxIncrease))
                return 0;
            if (!this.findError(removeElement(nums, 2), maxIncrease))
                return 0;
            return errorPos;
        }
        const dir = Math.sign(nums[1] - nums[0]);

        // Otherwise, the wrong element must be in the pair at errorPos
        // Check safety without errorPos
        if (errorPos + 1 >= nums.length)
            return 0;
        let safe = this.pairSafe(nums[errorPos - 1], nums[errorPos + 1], dir, maxIncrease);
        if (!safe) {
            // Check safety without errorPos - 1
            safe = this.pairSafe(nums[errorPos - 2], nums[errorPos], dir, maxIncrease)
                && this.pairSafe(nums[errorPos], nums[errorPos + 1], dir, maxIncrease);
            if (!safe)
                return errorPos;
        }

        // Safe up to errorPos + 1 after removing one element, check the rest
        for (let i = errorPos + 2; i < nums.length; i++) {
            if (!this.pairSafe(nums[i - 1], nums[i], dir, maxIncrease))
                return errorPos;
        }
        return 0;
    }
};

function removeElement(arr: Array<number>, idx: number): Array<number> {
    return arr.slice(0, idx).concat(arr.slice(idx + 1));
}
