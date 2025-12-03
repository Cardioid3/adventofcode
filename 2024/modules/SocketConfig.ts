import Path = require("node:path");
import { Server, Socket } from "socket.io";
import DayBase from './DayBase';
import { DayData } from "./DayData";
import { loadDay } from './DayManager';

let lastSession = 0;

export function setupSocket(io: Server, socket: Socket) {
    const sessionId = (lastSession++).toString();
    socket.join(sessionId);
    console.log(`Session ${sessionId}: connected`);

    let day: DayBase = null;
    socket.on('setDay', (d: DayData, callback: Function) => {
        try {
            day = loadDay(d, io, socket, sessionId);
            callback(null, { sessionId: sessionId });
        } catch (e) {
            callback(`Error loading day: ${e.message}`);
        }
    });

    socket.on('start', async (input: string, callback: Function) => {
        if (day === null) {
            callback('Day has not been loaded');
            return;
        }
        if (day.running) {
            callback('Day is already running', { disable: true });
            return;
        }

        input = Path.win32.normalize(input);
        if (Path.extname(input) !== '.txt') {
            callback('Input path is not a txt file');
            return;
        }
        console.log(`Session ${sessionId}: starting day ${day.data.number} using input file ${input}`);
        input = Path.resolve(day.data.dirName, input);

        day.start(input);
        callback();
    });

    socket.on('stop', (callback: Function) => {
        if (day === null) {
            callback('Day has not been loaded');
            return;
        }
        if (!day.running) {
            callback('Day is not running', { disable: true });
            return;
        }

        console.log(`Session ${sessionId}: stopping`);
        day.cancelling = true;
        callback();
    });

    socket.on('disconnect', () => {
        console.log(`Session ${sessionId}: disconnected`);

        if (day !== null) {
            console.log(`Session ${sessionId}: stopping day ${day.data.number}`);
            day.cancelling = true;
        }
    });
}