import { createServer } from 'node:http';
import { Server } from 'socket.io';
import Express = require('express');

import Pages = require('./modules/Pages');
import { setupSocket } from './modules/SocketConfig';

const app = Express();
app.set('view engine', 'ejs');
app.use(Express.static('public'));

app.get('/(index)?', Pages.indexPage);
app.get('/last', Pages.dayPage);
app.get('/:number(\\d+)', Pages.dayPage);
app.use(Pages.notFound);

const server = createServer(app);
const io = new Server(server);

io.on('connection', setupSocket.bind(null, io));

const port = process.env.port || 1337
server.listen(port, () => {
    console.log("App is listening");
});