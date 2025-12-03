import java.io.File;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.Scanner;

import java.io.FileNotFoundException;

enum Tile { Wrap, Space, Wall }

class Player {
	int y; int x;
	int[] dir;

	public Player(int y, int x, int dy, int dx) {
		this.moveTo(y, x);
		this.dir = new int[] {dy, dx};
	}
	void moveTo(int y, int x) {
		this.y = y; this.x = x;
	}
	void turnLeft() {
		// Rotate 90 degrees CCW
		this.dir = new int[] { -this.dir[1], this.dir[0] };
	}
	void turnRight() {
		// Rotate 90 degrees CW
		this.dir = new int[] { this.dir[1], -this.dir[0] };
	}
	int password() {
		// 1000 * row + 4 * col + facing
		// Row & col are 1-indexed
		int pass = 1000 * (this.y + 1) + 4 * (this.x + 1);
		// Right = 0, down = 1, left = 2, up = 3
		if (this.dir[0] == 0) { // left/right
			pass += (1 - this.dir[1]);
		} else { // up/down
			pass += (2 - this.dir[0]);
		}
		return pass;
	}
}

class Map {
	ArrayList<ArrayList<Tile>> grid = new ArrayList<ArrayList<Tile>>();
	int height = 0; int width = 0;

	boolean tileExists(int y, int x) {
		return y >= 0 && y < this.grid.size() &&
		       x >= 0 && x < this.grid.get(y).size();
	}
	int[] findStart() {
		// Set position to first empty tile in the first row
		int y = 0; int x = 0;
		ArrayList<Tile> row = grid.get(y);
		while (row.get(x) != Tile.Space) {
			x++;
		}
		return new int[] {y, x};
	}
	int[] wrap(int y, int x, int dy, int dx) {
		// Wrap around to the nearest wrap spot
		// in the opposite direction
		do {
			y -= dy; x -= dx;
		} while (this.tileExists(y, x) &&
				 this.grid.get(y).get(x) != Tile.Wrap);
		y += dy; x += dx;
		return new int[] {y, x, 0};
	}
	int[] wrapCube(int y, int x, int dy, int dx, CubeNet cube) {
		// Wrap around to another cube face
		return cube.wrap(y, x, dy, dx);
	}
	void movePlayer(Player player, int dist, CubeNet cube) {
		// Move a number of steps
		int dy = player.dir[0]; int dx = player.dir[1];
		int y = player.y; int x = player.x;
		for (int i = 0; i < dist; i++) {
			int newY = y + dy; int newX = x + dx;
			int rotation = 0; // player may turn due to crossing cube edge
			if (!this.tileExists(newY, newX) ||
			    this.grid.get(newY).get(newX) == Tile.Wrap) {
				// Wrap around (either to the other side or around a cube)
				int[] newPos;
				if (cube == null) {
					newPos = this.wrap(newY, newX, dy, dx);
				} else {
					newPos = this.wrapCube(newY, newX, dy, dx, cube);
				}
				newY = newPos[0]; newX = newPos[1];
				rotation = newPos[2];
			}
			if (this.grid.get(newY).get(newX) == Tile.Wall) {
				// Cancel this & further steps
				break;
			}
			y = newY; x = newX;
			if (rotation > 0) {
				for (int j = 0; j < rotation; j++) {
					player.turnRight();
				}
				dy = player.dir[0]; dx = player.dir[1];
			}
		}
		player.moveTo(y, x);
	}
}

class Vector {
	// pos X = right; pos Y = down; pos Z = into screen
	static Vector POS_X = new Vector(1,0,0);
	static Vector POS_Y = new Vector(0,1,0);
	static Vector POS_Z = new Vector(0,0,1);
	static Vector NEG_X = new Vector(-1,0,0);
	static Vector NEG_Y = new Vector(0,-1,0);
	static Vector NEG_Z = new Vector(0,0,-1);

	int x; int y; int z;

	public Vector(int x, int y, int z) {
		this.x = x; this.y = y; this.z = z;
	}
	@Override
	public boolean equals(Object ob) {
		Vector rhs = (Vector)ob;
		return this.x == rhs.x && this.y == rhs.y && this.z == rhs.z;
	}
	@Override
	public int hashCode() {
		// Unique value if x,y,z are each -1, 0 or 1
		return 9*(this.x + 1) + 3*(this.y + 1) + this.z + 1;
	}
	int length() {
		// Manhattan
		return Math.abs(this.x) + Math.abs(this.y) + Math.abs(this.z);
	}
	Vector inv() {
		return new Vector(-this.x, -this.y, -this.z);
	}
	Vector cross(Vector rhs) {
		return new Vector(
			this.y*rhs.z - this.z*rhs.y,
			this.z*rhs.x - this.x*rhs.z,
			this.x*rhs.y - this.y*rhs.x
		);
	}
	Vector rotate(Vector axis) {
		// Rotatate 90 degrees around axis
		Vector cross = axis.cross(this);
		if (cross.length() == 0) {
			// Colinear with axis; no-op
			assert false;
			return this;
		} else {
			// Result of cross product
			// (rotates 90deg according to right-hand rule)
			return cross;
		}
	}
	String string() {
		return String.format("(%d,%d,%d)", this.x, this.y, this.z);
	}
}

class CubeFace {
	int mapY;
	int mapX;
	Vector centre; // Unit vector perpendicular to face
	Vector down; // Normal vector in the direction of pos Y on the net

	public CubeFace(Vector centre, Vector down) {
		this.centre = centre; this.down = down;
	}
}

class CubeOrientation {
	Vector face;
	Vector up;   Vector down;
	Vector left; Vector right;

	public CubeOrientation(Vector face, Vector down) {
		this.face = face;
		this.down = down;
		// Rotate around face centre to find other directions
		this.right = this.down .rotate(this.face);
		this.up    = this.right.rotate(this.face);
		this.left  = this.up   .rotate(this.face);
	}
	void moveUp() { // Left axis
		this.face  = this.face .rotate(this.left);
		this.up    = this.up   .rotate(this.left);
		this.down  = this.down .rotate(this.left);
	}
	void moveDown() { // Right axis
		this.face  = this.face .rotate(this.right);
		this.up    = this.up   .rotate(this.right);
		this.down  = this.down .rotate(this.right);
	}
	void moveLeft() { // Down axis
		this.face  = this.face .rotate(this.down);
		this.left  = this.left .rotate(this.down);
		this.right = this.right.rotate(this.down);
	}
	void moveRight() { // Up axis
		this.face  = this.face .rotate(this.up);
		this.left  = this.left .rotate(this.up);
		this.right = this.right.rotate(this.up);
	}
	void print() {
		System.out.println(String.format(
			"Face: %s, down: %s, right: %s, up: %s, left: %s",
			this.face.string(), this.down.string(), this.right.string(),
			this.up.string(), this.left.string()
		));
	}
}

class CubeNet {
	Map map;
	int edgeLength;
	CubeFace[][] faceMap;
	HashMap<Vector, CubeFace> faces;

	public CubeNet(Map map, int edgeLength) {
		this.map = map;
		this.edgeLength = edgeLength;

		// Make a list of cube faces, and a grid of the faces
		// corresponding to each tile on the map (scaled down by edgeLength)
		this.faces = new HashMap<Vector, CubeFace>();
		this.faceMap = new CubeFace[map.height/edgeLength][map.width/edgeLength];
		this.parseMap();
	}
	CubeFace addFace(Vector centre, Vector down, int y, int x) {
		CubeFace face = new CubeFace(centre, down);
		face.mapY = y*edgeLength; face.mapX = x*edgeLength;
		assert !this.faces.containsKey(centre);
		this.faces.put(face.centre, face);
		this.faceMap[y][x] = face;
		System.out.println(String.format(
			"Cube face added: centre %s, down %s, map %d,%d",
			face.centre.string(), face.down.string(), y, x
		));
		return face;
	}
	void parseMap() {
		// Set the first-encountered face on the map to the front face
		int y = 0; int x = 0;
		ArrayList<Tile> gridRow = this.map.grid.get(0);
		while (gridRow.get(x*edgeLength) == Tile.Wrap) {
			x++;
		}
		// Start on front face (neg Z), facing down (pos Y)
		CubeOrientation orient = new CubeOrientation(
			Vector.NEG_Z, Vector.POS_Y
		);
		this.addFace(orient.face, orient.down, y, x);

		// Add any faces to the right on the map
		while ((x + 1)*edgeLength < gridRow.size() &&
		       gridRow.get((x + 1)*edgeLength) != Tile.Wrap) {
			x++;
			orient.moveRight();
			this.addFace(orient.face, orient.down, y, x);
		}

		// Loop to fill in remaining rows
		ArrayList<Tile> nextRow;
		while ((y + 1)*edgeLength < map.height) {
			nextRow = this.map.grid.get((y + 1)*edgeLength);
			// Currently on rightmost face of previous row; move left
			// until there's a face below the current face on next row
			while (x >= 0 && (x*edgeLength >= nextRow.size() ||
			       nextRow.get(x*edgeLength) == Tile.Wrap)) {
				x--;
				orient.moveLeft();
			}
			assert nextRow.get(x*edgeLength) != Tile.Wrap;
			// Move down to the newly found face & add it
			y++;
			orient.moveDown();
			gridRow = nextRow;
			this.addFace(orient.face, orient.down, y, x);

			// Move left for further faces
			int refX = x;
			while ((x - 1) >= 0 &&
			       gridRow.get((x - 1)*edgeLength) != Tile.Wrap) {
				x--;
				orient.moveLeft();
				this.addFace(orient.face, orient.down, y, x);
			}
			// Move back right for further faces
			while (x < refX) {
				x++;
				orient.moveRight();
			}
			while ((x + 1)*edgeLength < gridRow.size() &&
				   gridRow.get((x + 1)*edgeLength) != Tile.Wrap) {
				x++;
				orient.moveRight();
				this.addFace(orient.face, orient.down, y, x);
			}
		}
		assert this.faces.size() == 6;
	}
	int[] wrap(int y, int x, int dy, int dx) {
		// Wrap around to another cube face in map coordinates
		// Undo the move to find the face we came from
		y -= dy; x -= dx;
		int fy = y / this.edgeLength; int fx = x / this.edgeLength;
		CubeFace face = this.faceMap[fy][fx];
		assert face != null;
		CubeOrientation orient = new CubeOrientation(face.centre, face.down);

		/*System.out.println(String.format(
			"Wrap from %d,%d in direction %d,%d",
			y, x, dy, dx
		));
		System.out.println(String.format(
			"- from face: centre %s, down %s, map %d,%d",
			face.centre.string(), face.down.string(), face.mapY, face.mapX
		));*/

		// Find face to move to & wrap around
		// position relative to current face
		int py = y % this.edgeLength; int px = x % this.edgeLength;
		if (dx == 0) {
			// Vertical move
			if (dy == 1) {
				// Down
				orient.moveDown();
				assert py == this.edgeLength - 1;
			} else if (dy == -1) {
				// Up
				orient.moveUp();
				assert py == 0;
			} else {assert false;}
			// Wrap to other side of new face
			py = this.edgeLength - 1 - py;

		} else if (dy == 0) {
			// Horizontal move
			if (dx == 1) {
				// Right
				orient.moveRight();
				assert px == this.edgeLength - 1;
			} else if (dx == -1) {
				// Left
				orient.moveLeft();
				assert px == 0;
			} else {assert false;}
			// Wrap to other side of new face
			px = this.edgeLength - 1 - px;

		} else {
			// invalid dy/dx
			assert false;
			return new int[] {y, x};
		}
		CubeFace newFace = this.faces.get(orient.face);
		/*System.out.println(String.format(
			"- to face: centre %s, down %s, map %d,%d",
			newFace.centre.string(), newFace.down.string(), newFace.mapY, newFace.mapX
		));*/

		// Find the correct edge of the new face
		int rotation = 0;
		Vector currentDown = orient.down;
		while (!currentDown.equals(newFace.down)) {
			currentDown = currentDown.rotate(newFace.centre);
			rotation++;
			// Rotate the relative position on the face
			int newPy = px;//this.edgeLength - 1 - px;
			int newPx = this.edgeLength - 1 - py;//py;
			py = newPy; px = newPx;
		}
		/*System.out.println(String.format(
			"- wraps to: %d,%d (turning right %d times)",
			newFace.mapY + py, newFace.mapX + px, rotation
		));*/
		return new int[] { newFace.mapY + py, newFace.mapX + px, rotation };
	}
}

public class Day22 {

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Parse map
		String line = fileReader.nextLine();
		Map map = new Map();
		while (!line.equals("")) {
			ArrayList<Tile> row = new ArrayList<Tile>(line.length());
			for (int i = 0; i < line.length(); i++) {
				Tile tile;
				switch (line.charAt(i)) {
					case '.': tile = Tile.Space; break;
					case '#': tile = Tile.Wall;  break;
					case ' ': tile = Tile.Wrap;  break;
					default:
						System.out.println(
							"Unknown map character: " + line.charAt(i)
						);
						continue;
				}
				row.add(tile);
			}
			map.grid.add(row);
			map.height++;
			map.width = Math.max(map.width, line.length());

			if (!fileReader.hasNextLine()) {return;}
			line = fileReader.nextLine();
		}
		// Blank line
		while (line.equals("")) {
			if (!fileReader.hasNextLine()) {return;}
			line = fileReader.nextLine();
		}
		int[] start = map.findStart();
		System.out.println(String.format(
			"Start location: (%d,%d)", start[0], start[1]
		));

		// Part 1: final position and facing after route
		// on a map with wraparound
		Player player1 = new Player(start[0], start[1], 0, 1);
		// Part 2: final position and facing after route on a cube
		Player player2 = new Player(start[0], start[1], 0, 1);
		int edgeLength = 50; // 4 for example
		CubeNet cube = new CubeNet(map, edgeLength);

		// Parse & follow route
		Scanner routeScan = new Scanner(line);
		// Split at every character except between digits
		routeScan.useDelimiter("(?<=\\D)|(?=\\D)");
		while (routeScan.hasNext()) {
			if (routeScan.hasNextInt()) {
				// Move by X tiles
				int dist = routeScan.nextInt();
				map.movePlayer(player1, dist, null);
				map.movePlayer(player2, dist, cube);
				/*System.out.println(String.format(
					"Moved to (%d,%d)", player2.y, player2.x
				));*/
			} else {
				// Turn
				String c = routeScan.next();
				switch (c) {
				case "L":
					player1.turnLeft();
					player2.turnLeft();
					break;
				case "R":
					player1.turnRight();
					player2.turnRight();
					break;
				default:
					System.out.println(
						"Unknown route character: " + c
					);
					continue;
				}
			}
		}

		System.out.println(String.format(
			"Final position on map: (%d,%d) facing (%d,%d)",
			player1.y, player1.x, player1.dir[0], player1.dir[1]
		));
		System.out.println("Password: " + player1.password());
		System.out.println(String.format(
			"Final position on cube: (%d,%d) facing (%d,%d)",
			player2.y + 1, player2.x + 1, player2.dir[0], player2.dir[1]
		));
		System.out.println("Password: " + player2.password());
	}
}

