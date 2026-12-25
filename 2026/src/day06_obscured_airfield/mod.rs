use core::panic;
use std::collections::HashMap;
use std::fs;
use std::path::PathBuf;

use regex::Regex;

pub fn run(path: PathBuf) {
	let contents = fs::read_to_string(path.join("input.txt"))
        .expect("Error reading input file");

    // Parse & reciprocate connections
    let line_ptn = Regex::new(r"^(\d+)\-((?:\d+,)*\d+)$").unwrap();
    let mut connections: HashMap<i32, Vec<i32>> = HashMap::new();
    for line in contents.lines() {
        let m = line_ptn.captures(line)
            .expect(format!("Failed to parse line {}", line).as_str());
        let (_, [from_light, to_lights]) = m.extract();
        let from_light = from_light.parse::<i32>().expect("");
        let to_lights: Vec<_> = to_lights.split(',')
            .map(|l| l.parse::<i32>().expect("")).collect();
 
        connections.entry(from_light).or_insert(Vec::new())
            .extend(&to_lights);
        for light in &to_lights {
            connections.entry(*light).or_insert(Vec::new())
                .push(from_light);
        }
    }

    let num_lights = connections.len();
    let grid_size = (num_lights as f64).sqrt();
    if grid_size % 2f64 != 1f64 {
        panic!("number of lights {num_lights} is not an odd perfect square");
    }
    let grid_size = grid_size as usize;
    println!("Number of lights: {num_lights} = {grid_size}^2");

    // Part 1: id of centre light in grid
    // Part 2: coords of light 2026 in correct orientation based on lights 1,2,3
    let light1_coords = (47, 30);
    let light2_coords = (29, 59);
    let light3_coords = (56, 35);
    let target_light = 2026;
    // For example input:
    // let light1_coords = (11, 20);
    // let light2_coords = (10, 22);
    // let light3_coords = (12, 20);
    // let target_light = 7;

    let light_pos_requests = Vec::from([1, 2, 3, target_light]);
    let (centre_light, light_pos) = traverse_grid(&connections, grid_size, light_pos_requests);

    println!("Centre light: {centre_light}");
    let (x, y) = get_target_coords(light_pos, target_light, light1_coords, light2_coords, light3_coords);
    println!("Coords for light 2026: {x}, {y}");
}

fn get_target_coords(light_pos: HashMap<i32, (i32, i32)>, target_light: i32, light1_coords: (i32, i32), light2_coords: (i32, i32), light3_coords: (i32, i32)) -> (i32, i32) {
    let (c1x, c1y) = light1_coords;
    let (c2x, c2y) = light2_coords;
    let (c3x, c3y) = light3_coords;
    let (p1x, p1y) = light_pos[&1];
    let (p2x, p2y) = light_pos[&2];
    let (p3x, p3y) = light_pos[&3];
    let (ptx, pty) = light_pos[&target_light];

    // Try all eight possible orientations & check for contradictions in position diffs
    for i in 0..8 {
        let x_flip = (i & 1) * 2 - 1;
        let y_flip = (i & 2) - 1;
        let transpose = (i & 4) != 0;

        let mut p1x = p1x * x_flip;
        let mut p1y = p1y * y_flip;
        let mut p2x = p2x * x_flip;
        let mut p2y = p2y * y_flip;
        let mut p3x = p3x * x_flip;
        let mut p3y = p3y * y_flip;
        if transpose {
            (p1x, p1y) = (p1y, p1x);
            (p2x, p2y) = (p2y, p2x);
            (p3x, p3y) = (p3y, p3x);
        }
        if (p2x - p1x) != (c2x - c1x) || (p2y - p1y) != (c2y - c1y) {
            continue;
        }
        if (p3x - p1x) != (c3x - c1x) || (p3y - p1y) != (c3y - c1y) {
            continue;
        }
        
        // orientation found; add position offset & return
        let mut ptx = ptx * x_flip;
        let mut pty = pty * y_flip;
        if transpose { (ptx, pty) = (pty, ptx); }
        return (ptx + c1x - p1x, pty + c1y - p1y);
    }

    panic!("no solution found");
}

struct RequestedGridData {
    light_pos_requests: Vec<i32>,
    light_pos: HashMap<i32, (i32, i32)>,
    centre_pos: usize,
    centre_light: i32
}

struct Neighbour<'a> { id: &'a i32, degree: usize }

fn traverse_grid(connections: &HashMap<i32, Vec<i32>>, grid_size: usize, light_pos_requests: Vec<i32>) -> (i32, HashMap<i32, (i32, i32)>) {
    const PRINT_GRID:bool = false;

    let mut req = RequestedGridData {
        light_pos_requests: light_pos_requests,
        light_pos: HashMap::new(),
        centre_pos: grid_size / 2,
        centre_light: 0
    };

    let mut this_row = vec![0; grid_size];
    let mut next_row = vec![0; grid_size];
    // Assign any corner light (2 connections) to the top-left corner
    // and fill in its two neighbours
    for (light, conns) in connections {
        if conns.len() == 2 {
            set_light(&mut this_row, 0, 0, *light, &mut req);
            set_light(&mut this_row, 1, 0, conns[0], &mut req);
            set_light(&mut next_row, 0, 1, conns[1], &mut req);
            break;
        }
    }
    if this_row[0] == 0 {
        panic!("no corner found");
    }

    // Fill in the neighbours of the edge lights on the top row
    for x in 1..(grid_size - 1) {
        // Two not yet filled-in neighbours: an edge or corner light (degree 2/3)
        // to the right and a degree-4 light down
        let new_nbs = get_unused_neighbours(connections,
            this_row[x], &[this_row[x - 1]]);
        assert_eq!(new_nbs.len(), 2);
        set_light(&mut this_row, x + 1, 0, *new_nbs[0].id, &mut req);
        set_light(&mut next_row, x, 1, *new_nbs[1].id, &mut req);
    }

    // Fill in the light below the top right corner
    let new_nbs = get_unused_neighbours(connections,
        this_row[grid_size - 1], &[this_row[grid_size - 2]]);
    assert_eq!(new_nbs.len(), 1);
    set_light(&mut next_row, grid_size - 1, 1, *new_nbs[0].id, &mut req);

    if PRINT_GRID {
        println!("{this_row:?}");
        println!("{next_row:?}");
    }

    // Fill in each remaining row based on the two rows above
    for y in 1..(grid_size - 1) {
        let prev_row = this_row;
        this_row = next_row;
        next_row = vec![0; grid_size];

        // Left edge
        let new_nbs = get_unused_neighbours(connections,
            this_row[0], &[prev_row[0], this_row[1]]);
        assert_eq!(new_nbs.len(), 1);
        set_light(&mut next_row, 0, y + 1, *new_nbs[0].id, &mut req);

        // Middle
        for x in 1..(grid_size - 1) {
            let new_nbs = get_unused_neighbours(connections,
                this_row[x], &[prev_row[x], this_row[x - 1], this_row[x + 1]]);
            assert_eq!(new_nbs.len(), 1);
            set_light(&mut next_row, x, y + 1, *new_nbs[0].id, &mut req);
        }

        // Right edge
        let new_nbs = get_unused_neighbours(connections,
            this_row[grid_size - 1], &[prev_row[grid_size - 1], this_row[grid_size - 2]]);
        assert_eq!(new_nbs.len(), 1);
        set_light(&mut next_row, grid_size - 1, y + 1, *new_nbs[0].id, &mut req);

        if PRINT_GRID {
            println!("{next_row:?}");
        }
    }

    return (req.centre_light, req.light_pos);
}

fn set_light(row: &mut Vec<i32>, x: usize, y: usize, id: i32, req: &mut RequestedGridData) {
    row[x] = id;

    if x == req.centre_pos && y == req.centre_pos {
        req.centre_light = id;
    }
    if req.light_pos_requests.contains(&id) {
        req.light_pos.insert(id, (x as i32, y as i32));
    }
}

fn get_unused_neighbours<'a>(connections: &'a HashMap<i32, Vec<i32>>, light: i32, known_neighbours: &[i32]) -> Vec<Neighbour<'a>> {
    let mut new_nbs: Vec<_> = connections[&light]
        .iter().filter(|l| !known_neighbours.contains(*l))
        .map(|l| Neighbour { id: l, degree: connections[l].len() }).collect();
    if new_nbs.len() > 1 {
        // Sort neighbours by their degree
        new_nbs.sort_by(|a, b| a.degree.cmp(&b.degree));
    }
    return new_nbs;
}