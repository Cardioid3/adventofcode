let network = null;
dayBody.on('dayLoaded', () => {
    let edges = [];
    const nodes = new Map();
    const container = $('#networkContainer');

    socket.on('reset', () => {
        if (network !== null) {
            network.destroy();
            network = null;
        }
        edges = [];
        nodes.clear();
    })
    socket.on('edges', es => {
        edges.push(...es.map(([a, b]) => ({ from: a, to: b, color: { inherit: 'both' } })));
    });
    socket.on('nodes', (ns, color) => {
        for (const n of ns) {
            const node = { id: n, label: n };
            if (color) { node.color = color; }
            nodes.set(n, node);
        }
    });
    $('#networkDraw').on('click', () => {
        const data = {
            nodes: new vis.DataSet([...nodes.values()]),
            edges: new vis.DataSet(edges)
        };
        const options = {
            layout: {
                improvedLayout: false
            }
        };
        network = new vis.Network(container.get(0), data, options);
    });
});