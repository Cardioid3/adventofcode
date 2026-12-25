use std::fs;
use std::path::PathBuf;

const TREE: u8 = '#' as u8;

pub fn run(path: PathBuf) {
    let contents = fs::read_to_string(path.join("input.txt"))
        .expect("Error reading input file");

    let grid: Vec<_> = contents.lines().map(|l| l.as_bytes()).collect();
    // Tree x positions on each line
    let tree_positions: Vec<Vec<_>> = grid.iter()
        .map(|line| line
            .iter().enumerate()
            .filter(|(_, v)| **v == TREE)
            .map(|(i, _)| i).collect()
        ).collect();

    // Part 1: number of tree quadruplets forming grid-aligned squares
    let mut num_aligned_squares = 0;

    // Part 2: number of tree quadruplets forming any square
    let mut num_total_squares = 0;

    // Iterate over all potential top (or top-left if rotated) square edges
    // Start with potential top-right (or top) vertices (can't be on the last line)
    for yb in 0..(grid.len() - 1) {
        for xb in tree_positions[yb].iter() {
            // Pair with potential top-left (or left) vertices by
            // iterating over trees to the left (or down-left)
            for ya in yb..grid.len() {
                for xa in tree_positions[ya].iter()
                .take_while(|x| *x < xb) {
                    // Check if the remaining two trees for the square exist
                    if check_square(&grid, *xa, ya, *xb, yb) {
                        num_total_squares += 1;
                        if ya == yb {
                            num_aligned_squares += 1;
                        }
                    }
                }
            }
        }
    }

    println!("Number of aligned squares: {num_aligned_squares}");
    println!("Total number of squares: {num_total_squares}");
}

fn check_square(grid: &Vec<&[u8]>, xa: usize, ya: usize, xb: usize, yb: usize) -> bool {
    // Assume xa<xb, ya<=yb, and equal-size grid rows
    let dx = xb - xa;
    let dy = ya - yb;
    // Bottom right (or right) vertex
    let xc = xb + dy;
    let yc = yb + dx;
    // Bottom left (or bottom) vertex
    let xd = xa + dy;
    let yd = ya + dx;
    assert_eq!(xd + dx, xc);
    assert_eq!(yd - dy, yc);

    if yd >= grid.len() || xc >= grid[yc].len() {
        return false;
    }
    return grid[yd][xd] == TREE && grid[yc][xc] == TREE;
}
