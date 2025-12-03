import { Request, Response } from 'express';
import DM = require('./DayManager');

export function indexPage(req: Request, res: Response) {
    const days = DM.getAllDayDatas();
    const data = {
        "days": days
    };
    res.render('pageIndex', data);
}

export function dayPage(req: Request, res: Response) {
    const num = parseInt(req.params.number
        ?? DM.getLastDayData().number);
    const version = req.query.version ? parseInt(req.query.version) : null;
    const day = DM.getDayData(num, version);
    if (day == null) {
        notFound(req, res);
        return;
    }

    const clientFiles = DM.copyClientFiles(day);
    const data = {
        'day': day,
        'prevDayNumber': DM.getDayDir(num - 1) ? (num - 1) : null,
        'nextDayNumber': DM.getDayDir(num + 1) ? (num + 1) : null,
        'clientFiles': clientFiles,
        'clientBody': clientFiles['Body.ejs'] || clientFiles['Body.html'] || null,
        'clientCSS': clientFiles['Style.css'] || null,
        'clientJS': clientFiles['Client.js'] || null
    };
    res.render('pageDay', data);
}

export function notFound(req: Request, res: Response) {
    res.status(404).render('pageNotFound');
}
