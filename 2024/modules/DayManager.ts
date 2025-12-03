import FS = require("node:fs");
import Path = require("node:path");
import { Server, Socket } from 'socket.io';
import DayBase from './DayBase';
import { DayData }  from "./DayData";

const dayPtn = RegExp('^Day (\\d\\d) - (.+)$');
export function parseDay(dirName: string, version: number = null): DayData {
    const m = dayPtn.exec(dirName);
    if (m === null) {
        throw new Error(`Failed to match day folder name: "${dirName}"`);
    }
    return {
        number: parseInt(m[1]),
        name: m[2],
        dirName: dirName,
        version: version
    } satisfies DayData;
}

export function getDayDir(number: number): string | null {
    const matches: string[] = FS.globSync(
        'Day ' + number.toString().padStart(2, '0') + ' - *');
    if (matches.length == 0) {
        return null;
    }
    return matches[0];
}

export function getDayData(number: number, version: number = null): DayData | null {
    const dayDir = getDayDir(number);
    return dayDir && parseDay(dayDir, version);
}

export function getAllDayDatas(): DayData[] {
    const matches: string[] = FS.globSync('Day ?? - *');
    return matches.map(parseDay);
}

export function getLastDayData(): DayData {
    const matches: string[] = FS.globSync('Day ?? - *');
    return parseDay(matches[matches.length - 1]);
}

export function copyClientFiles(day: DayData): { [name: string]: string } {
    const fileDict = {};

    // Find files named "Day<N><something>"
    const dayPrefix = `Day${day.number}`;
    const files = FS.globSync(`${day.dirName}/${dayPrefix}[A-Za-z]*.*`);

    const outFolder = Path.join('public', `day${day.number}`);
    if (files.length > 0 && !FS.existsSync(outFolder)) {
        FS.mkdirSync(outFolder);
    }

    for (let file of files) {
        file = Path.win32.normalize(file);
        var name = Path.basename(file).substring(dayPrefix.length);

        // Copy to public
        const newPath = Path.join(outFolder, name);
        FS.copyFileSync(file, newPath);
        fileDict[name] = Path.relative('public', newPath).replace('\\', '/');
    }
    return fileDict;
}

export function loadDay(data: DayData, io: Server, socket: Socket, sessionId: string): DayBase {
    console.log(`Loading day ${data.number}`);
    let path = `../${data.dirName}/Day${data.number}`;
    if (Number.isInteger(data.version)) {
        path += `_v${data.version}`;
    }
    const dayMod = require(path);
    return new dayMod.default(data, io, socket, sessionId);
}
