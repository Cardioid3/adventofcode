import java.awt.geom.Area;
import java.awt.geom.Path2D;
import java.awt.geom.PathIterator;
import java.awt.Shape;
import java.io.File;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Collections;
import java.util.Iterator;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Range implements Comparable<Range> {
	int start;
	int end;
	public Range(int start, int end) {
		this.start = start;
		this.end = end;
	}
	int length() {
		return this.end - this.start + 1;
	}
	void union(Range other) {
		assert this.end >= other.start && other.end >= this.start;
		this.start = Math.min(this.start, other.start);
		this.end = Math.max(this.end, other.end);
	}
	public int compareTo(Range rhs) {
		// Sort by start, then end
		if (this.start != rhs.start) {
			return this.start - rhs.start;
		}
		return this.end - rhs.end;
	}
	String string() {
		return String.format("[%d,%d]", this.start, this.end);
	}
}

public class Day15 {

	static Area rhombus(float cx, float cy, float dist) {
		Path2D.Float s = new Path2D.Float();
		s.moveTo(cx, cy - dist);
		s.lineTo(cx + dist, cy);
		s.lineTo(cx, cy + dist);
		s.lineTo(cx - dist, cy);
		return new Area(s);
	}

	static Area square(float x0, float y0, float x1, float y1) {
		Path2D.Float s = new Path2D.Float();
		s.moveTo(x0, y0);
		s.lineTo(x1, y0);
		s.lineTo(x1, y1);
		s.lineTo(x0, y1);
		return new Area(s);
	}

	static float[] parseSubpath(PathIterator it) {
		// Print subpath & return its centroid
		ArrayList<float[]> points = new ArrayList<float[]>();
		float[] coords = new float[6];
		float centreX = 0, centreY = 0;
		System.out.print("-");
		while (!it.isDone()) {
			int segmentType = it.currentSegment(coords);
			if (segmentType == PathIterator.SEG_MOVETO &&
			    points.size() > 0) {
				// Start of the subpath after this one; quit loop
				break;
			} else if (segmentType == PathIterator.SEG_CLOSE) {
				// Ignore closepaths
				it.next();
				continue;
			}

			// Add point
			assert (segmentType == PathIterator.SEG_LINETO ||
			        segmentType == PathIterator.SEG_MOVETO);
			points.add(new float[] { coords[0], coords[1] });
			centreX += coords[0]; centreY += coords[1];
			System.out.print(String.format(
				" %s,%s", coords[0], coords[1]
			).replaceAll("\\.0\\b", ""));
			it.next();
		}
		// Remove duplicate start/end point
		if (points.size() >= 2 &&
		    Arrays.equals(points.get(0), points.get(points.size() - 1))) {
			points.remove(points.size() - 1);
			centreX -= points.get(0)[0]; centreY -= points.get(0)[1];
		}

		centreX /= points.size();  centreY /= points.size();
		System.out.println(String.format(
			" (centre: %s,%s)", centreX, centreY
		).replaceAll("\\.0\\b", ""));
		return new float[] { centreX, centreY };
	}

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		Pattern sensorPtn = Pattern.compile(
			"Sensor at x=(\\-?\\d+), y=(\\-?\\d+): closest beacon is at x=(\\-?\\d+), y=(\\-?\\d+)"
		);

		// Part 1: find number of spots that can't have beacons in row 2M
		// Too many for a complete list (even in 1D), so use ranges
		int rowY = 2_000_000;
		ArrayList<Range> noBeacon = new ArrayList<Range>();

		//Part 2: find the one spot outside the reach of the sensors
		Area sensorArea = new Area();

		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			Matcher m = sensorPtn.matcher(line);
			if (m.matches()) {
				int sensorX = Integer.parseInt(m.group(1));
				int sensorY = Integer.parseInt(m.group(2));
				int beaconX = Integer.parseInt(m.group(3));
				int beaconY = Integer.parseInt(m.group(4));
				// Calculate distance to closest beacon
				int dist = Math.abs(beaconX - sensorX) + Math.abs(beaconY - sensorY);

				// Find intersection of target row with the
				// diamond-shaped region around the scanner
				int crossR = dist - Math.abs(sensorY - rowY);
				if (crossR >= 0) {
					// Intersection is a line segment from
					// x = sensorX-crossR to x = sensorX+crossR, but
					// may be broken up by the actual beacon
					if (beaconY == rowY) {
						// Two lines (unless the beacon is on the edge)
						System.out.print(String.format(
							"Sensor (%d,%d) (dist %d) intersects row %d at ",
							sensorX, sensorY, dist, rowY
						));
						if (beaconX > sensorX - crossR) {
							Range range = new Range(sensorX - crossR, beaconX - 1);
							noBeacon.add(range);
							System.out.print(range.string() + " ");
						}
						if (beaconX < sensorX + crossR) {
							Range range = new Range(beaconX + 1, sensorX + crossR);
							noBeacon.add(range);
							System.out.print(range.string() + " ");
						}
						System.out.println();
					} else {
						// One range
						Range range = new Range(sensorX - crossR, sensorX + crossR);
						noBeacon.add(range);
						System.out.println(String.format(
							"Sensor (%d,%d) (dist %d), intersects row %d at %s",
							sensorX, sensorY, dist, rowY, range.string()
						));
					}
				}
				// Add diamond to the union of sensor regions
				Area rhom = rhombus((float)sensorX, (float)sensorY, (float)dist);
				sensorArea.add(rhom);
			} else {
				System.out.println("Unmatched line: " + line);
			}
		}

		// Combine overlapping ranges & count beaconless spots
		Collections.sort(noBeacon);
		Iterator<Range> rangeIt = noBeacon.iterator();
		int count = 0;
		if (rangeIt.hasNext()) {
			Range thisRange = rangeIt.next();
			while (rangeIt.hasNext()) {
				Range nextRange = rangeIt.next();
				assert thisRange.compareTo(nextRange) <= 0;
				if (nextRange.start <= thisRange.end) {
					// Ranges overlap; take union
					thisRange.union(nextRange);
					rangeIt.remove();
				} else {
					// No overlap; add count & move to next
					count += thisRange.length();
					thisRange = nextRange;
				}
			}
			// Add final range length
			count += thisRange.length();
		}

		System.out.println(String.format(
			"Number of spots in row %d that can't have beacons: %d",
			rowY, count
		));
		System.out.println();

		// Subtract sensor regions from 4M x 4M square to find distress beacon
		int regionSize = 4_000_000;
		Area region = square(0f, 0f, (float)regionSize, (float)regionSize); // example: 20f, 20f
		region.subtract(sensorArea);

		System.out.println("Regions that may have missing beacons:");
		PathIterator regionIt = region.getPathIterator(null);
		while (!regionIt.isDone()) {
			float[] pathCentre = parseSubpath(regionIt);
			long tuneFreq = (long)Math.round(pathCentre[0]) * (long)regionSize
			              + (long)Math.round(pathCentre[1]);
			System.out.println("-- Tuning frequency: " + tuneFreq);
		}
	}
}
