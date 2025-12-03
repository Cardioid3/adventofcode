import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day9 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        // Read disk map as a sequence of digits
        const diskMap = (await this.readFile(input))
            .split('').map(n => parseInt(n));
        const numFiles = Math.floor((diskMap.length + 1) / 2);

        // Part 1: checksum after moving blocks at the end to free space at the beginning
        let totalChecksum = 0;

        // Go through files from left to right, filling gaps with files from the end
        const fragmenter = new BlockFragmenter(diskMap);
        let fileId = 0;
        let startIndex = 0;
        while (fileId < numFiles) {
            // Even index: add checksum for this file
            const fileBlocks = diskMap[2 * fileId];
            totalChecksum += getChecksum(fileId, startIndex, fileBlocks);
            startIndex += fileBlocks;

            // Odd index: free space, move blocks here from the end of the map
            const spaceBlocks = diskMap[2 * fileId + 1];
            totalChecksum += fragmenter.fillFreeSpace(startIndex, spaceBlocks, fileId);
            startIndex += spaceBlocks;

            // Move to next file
            fileId++;
            if (fileId == fragmenter.currentFileId) {
                // Met in the middle: add remaining blocks & finish
                totalChecksum += getChecksum(fileId, startIndex, fragmenter.currentFileBlocks);
                break;
            }

            if (this.cancelling) { return 'Cancelled'; }
        }

        this.logLine(`Total checksum with fragmentation: ${totalChecksum}`);

        // Part 2: checksum after moving whole files to the leftmost free space big enough
        totalChecksum = 0;
        const finder = new FreeSpaceFinder(diskMap);

        // Continue the loop to find the start index of the last file
        while (fileId < numFiles - 1) {
            startIndex += diskMap[2 * fileId] + diskMap[2 * fileId + 1];
            fileId++;
            if (this.cancelling) { return 'Cancelled'; }
        }

        // Go back through files from right to left
        while (fileId >= 0) {
            const fileSize = diskMap[2 * fileId];
            // Try moving the file as far left as possible
            let sum = finder.findFreeSpace(fileId, fileSize);
            if (sum !== null) {
                totalChecksum += sum;
            } else {
                // File can't move; add checksum for current position
                totalChecksum += getChecksum(fileId, startIndex, fileSize);
            }

            fileId--;
            startIndex -= diskMap[2 * fileId] + diskMap[2 * fileId + 1];

            if (this.cancelling) { return 'Cancelled'; }
        }

        this.logLine(`Total checksum for whole files: ${totalChecksum}`);
    }
};

function getChecksum(fileId: number, startIndex: number, numBlocks: number): number {
    // id * (sum of block indices) = id * num blocks * (avg of block indices)
    return fileId * numBlocks * (startIndex + (numBlocks - 1) / 2);
}

class BlockFragmenter {
    private diskMap: number[];
    currentFileId: number;
    currentFileBlocks: number;

    constructor(diskMap: number[]) {
        this.diskMap = diskMap;
        // Start at the last file (the last even index)
        this.currentFileId = Math.floor((this.diskMap.length - 1) / 2);
        // Number of blocks not yet moved for this file
        this.currentFileBlocks = this.diskMap[this.currentFileIndex];
    }

    get currentFileIndex() {
        return 2 * this.currentFileId;
    }

    fillFreeSpace(startIndex: number, space: number, stopAtId: number): number {
        // Take 'space' blocks from the end & decrement counters;
        // return total checksum for these blocks
        let checksum = 0;
        while (space > 0) {
            if (this.currentFileId === stopAtId)
                break;

            const numMoved = Math.min(space, this.currentFileBlocks);
            checksum += getChecksum(this.currentFileId, startIndex, numMoved);

            startIndex += numMoved;
            space -= numMoved;
            this.currentFileBlocks -= numMoved;
            if (this.currentFileBlocks === 0) {
                // Next block
                this.currentFileId--;
                this.currentFileBlocks = this.diskMap[this.currentFileIndex];
            }
        }
        return checksum;
    }
}

type FreeChunk = {
    spaceId: number;
    blockIndex: number;
    size: number;
}

class FreeSpaceFinder {
    private diskMap: number[];
    // Remaining chunks of empty space found in diskMap, loaded up to index
    private freeChunks: Array<FreeChunk> = [];
    private nextSpaceId: number = 0; // matches id of preceding file in map
    private nextBlockIndex: number = 0;

    constructor(diskMap: number[]) {
        this.diskMap = diskMap;
        // Add the size of the first file to get the block index of the first free space
        this.nextBlockIndex += this.diskMap[0];
    }

    findFreeSpace(fileId: number, fileSize: number): number {
        // Find the leftmost free chunk before fileId that is large enough
        let i = 0;
        let chunk: FreeChunk;
        let sum: number = null;
        while (i < this.freeChunks.length && (chunk = this.freeChunks[i]).spaceId < fileId) {
            if (chunk.size >= fileSize) {
                // File fits; remove filled blocks from chunk & return checksum
                sum = getChecksum(fileId, chunk.blockIndex, fileSize);
                if (chunk.size == fileSize) {
                    // Remove chunk
                    this.freeChunks.splice(i, 1);
                } else {
                    // Remove filled blocks from chunk
                    chunk.blockIndex += fileSize;
                    chunk.size -= fileSize;
                }
                return sum;
            }
            i++;
        }

        // No large enough chunk found yet; load new ones from disk map
        while (this.nextSpaceId < fileId) {
            const nextChunkSize = this.diskMap[2 * this.nextSpaceId + 1];
            if (nextChunkSize >= fileSize) {
                // File fits
                sum = getChecksum(fileId, this.nextBlockIndex, fileSize);
                if (nextChunkSize > fileSize) {
                    // Add remainder of new chunk to list
                    this.freeChunks.push({
                        spaceId: this.nextSpaceId,
                        blockIndex: this.nextBlockIndex + fileSize,
                        size: nextChunkSize - fileSize
                    });
                }
            } else {
                // Add entire new chunk to list
                this.freeChunks.push({
                    spaceId: this.nextSpaceId,
                    blockIndex: this.nextBlockIndex,
                    size: nextChunkSize
                });
            }

            // Update index with the size of the chunk and the following file
            this.nextSpaceId++;
            this.nextBlockIndex += nextChunkSize + (this.diskMap[2 * this.nextSpaceId] || 0);
            if (sum != null)
                return sum;
        }

        // No large enough chunk found
        return null;
    }
}