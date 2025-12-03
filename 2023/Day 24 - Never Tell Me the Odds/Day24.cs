using System.Numerics;
using System.Text.RegularExpressions;

namespace AOC2023.Day24
{
    internal class Day24(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 24;
        public override string Title => "Never Tell Me the Odds";

        private readonly Regex hailPtn = new(@"^(-?\d+), +(-?\d+), +(-?\d+) +@ +(-?\d+), +(-?\d+), +(-?\d+)$");

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Part 1: number of hailstones whose future XY paths intersect
            // within the given bounds
            List<Hailstone> hail = new();
            long numIntersections = 0;
            //long minX = 7; long maxX = 27;
            //long minY = 7; long maxY = 27;
            long minX = 200000000000000; long maxX = 400000000000000;
            long minY = 200000000000000; long maxY = 400000000000000;

            int i = 0;
            foreach (string line in ReadLines(inputPath))
            {
                Match match = hailPtn.Match(line);
                if (!match.Success)
                {
                    throw new Exception($"Hailstone match failed: {line}");
                }
                List<long> coords = match.Groups.Values.Skip(1)
                    .Select(g => long.Parse(g.Value)).ToList();
                Hailstone hailstone = new(
                    coords[0], coords[1], coords[2],
                    coords[3], coords[4], coords[5]);
                hail.Add(hailstone);

                // Check this hailstone against all previous ones for intersections
                foreach (Hailstone other in hail.Take(i))
                {
                    Vector<float>? isn = hailstone.XYIntersection(other);
                    if (isn != null
                        && isn.X >= minX && isn.X <= maxX
                        && isn.Y >= minY && isn.Y <= maxY)
                    {
                        //writer.WriteLine($"Hailstones {hailstone.Position} and {other.Position} cross at {isn}");
                        numIntersections++;
                    }
                }

                i++;
            }

            writer.WriteLine();
            writer.WriteLine($"Total 2d intersections: {numIntersections}");

            // Part 2: find the rock trajectory that hits all hailstones
            Hailstone? rock = null;
            // Use Newton's method based on three hailstone trajectories
            double threshold = 1e-18; // should be enough, given input positions are 15 digits
            int maxIters = 100;

            // Iterate over all triplets of three hailstones in case the first doesn't give a solution
            writer.WriteLine();
            i = 0;
            foreach ((Hailstone h1, Hailstone h2, Hailstone h3) in Triples(hail))
            {
                RockSolver rs = new(hail[0], hail[1], hail[2]);

                if (rs.TrySolve(threshold, maxIters, out int iters))
                {
                    rock = rs.GetRock();
                    writer.WriteLine($"Triplet {i}: solution found after {iters} iters");
                    break;
                }
                else
                {
                    writer.WriteLine($"Triplet {i}: no solution found after {iters} iters");
                }
                i++;
            }

            writer.WriteLine();
            if (rock != null)
            {
                long coordSum = rock.Position.X + rock.Position.Y + rock.Position.Z;
                writer.WriteLine($"Rock start position: {rock.Position}");
                writer.WriteLine($"Rock velocity: {rock.Velocity}");
                writer.WriteLine($"Sum of coordinates: {coordSum}");
            }
            else
            {
                writer.WriteLine("No solution found for any hailstone triple");
            }
        }

        private static IEnumerable<(T,T,T)> Triples<T>(ICollection<T> arr)
        {
            for (int i = 0; i < arr.Count - 2; i++)
            {
                T ti = arr.ElementAt(i);
                for (int j = i + 1; j < arr.Count - 1; j++)
                {
                    T tj = arr.ElementAt(j);
                    for (int k = j + 1; k < arr.Count; k++)
                    {
                        T tk = arr.ElementAt(k);
                        yield return (ti, tj, tk);
                    }
                }
            }
        }
    }

    internal record Vector<T>(T X, T Y, T Z) where T : INumber<T>
    {
        public override string ToString() => $"({X}, {Y}, {Z})";
        public static Vector<T> operator +(Vector<T> a, Vector<T> b)
            => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vector<T> operator -(Vector<T> a, Vector<T> b)
            => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vector<T> operator *(T s, Vector<T> a)
            => new(s * a.X, s * a.Y, s * a.Z);
        public static Vector<T> operator *(Vector<T> a, T s)
            => s * a;
        public T SqNorm() => X * X + Y * Y + Z * Z;
        public Vector<U> Cast<U>() where U : INumber<U>, IConvertible
        {
            return new((U)Convert.ChangeType(X, typeof(U)),
                (U)Convert.ChangeType(Y, typeof(U)),
                (U)Convert.ChangeType(Z, typeof(U)));
        }
    }

    internal class Hailstone
    {
        public readonly Vector<long> Position;
        public readonly Vector<long> Velocity;

        public Hailstone(Vector<long> position, Vector<long> velocity)
        {
            Position = position;
            Velocity = velocity;
        }

        public Hailstone(long px, long py, long pz, long vx, long vy, long vz)
        {
            Position = new Vector<long>(px, py, pz);
            Velocity = new Vector<long>(vx, vy, vz);
        }

        public Vector<float>? XYIntersection(Hailstone other)
        {
            (long px1, long py1, _) = Position;
            (long vx1, long vy1, _) = Velocity;
            (long px2, long py2, _) = other.Position;
            (long vx2, long vy2, _) = other.Velocity;

            // px1 + vx1 * t1 = px2 + vx2 * t2
            // py1 + vy1 * t1 = py2 + vy2 * t2
            // =>
            // t1 = ((py2-py1)*vx2 - (px2-px1)*vy2) / (vy1*vx2 - vx1*vy2)
            // t2 = ((py2-py1)*vx1 - (px2-px1)*vy1) / (vy1*vx2 - vx1*vy2)
            float dv = (vy1 * vx2 - vx1 * vy2);
            if (dv != 0) // not parallel
            {
                float t1 = ((py2 - py1) * vx2 - (px2 - px1) * vy2) / dv;
                float t2 = ((py2 - py1) * vx1 - (px2 - px1) * vy1) / dv;
                // Intersections only count for future positions
                if (t1 >= 0 && t2 >= 0)
                {
                    return new Vector<float>(
                        px1 + vx1 * t1,
                        py1 + vy1 * t1,
                        0
                    );
                }
            }

            return null;
        }
    }

    internal class RockSolver(Hailstone h1, Hailstone h2, Hailstone h3)
    {
        private readonly Hailstone Ref = h1;
        private readonly Vector<double> P2 = (h2.Position - h1.Position).Cast<double>();
        private readonly Vector<double> V2 = (h2.Velocity - h1.Velocity).Cast<double>();
        private readonly Vector<double> P3 = (h3.Position - h1.Position).Cast<double>();
        private readonly Vector<double> V3 = (h3.Velocity - h1.Velocity).Cast<double>();

        // Starting guess for t1, t2, t3
        public Vector<double> Tn = new(0, 1, 2);

        // Equation to solve using Newton's method
        public Vector<double> F(double t1, double t2, double t3)
            => (P2 + V2 * t2) * (t3 - t1) - (P3 + V3 * t3) * (t2 - t1);

        // Partial derivatives with respect to t1, t2, t3
        private Vector<double> DFdt1(double t2, double t3)
            => (P3 + V3 * t3) - (P2 + V2 * t2);
        private Vector<double> DFdt2(double t1, double t3)
            => V2 * (t3 - t1) - (P3 + V3 * t3);
        private Vector<double> DFdt3(double t1, double t2)
            => (P2 + V2 * t2) - V3 * (t2 - t1);

        public Hailstone GetRock()
        {
            // Work backwards from the time solutions found to get the rock velocity and position
            (double t1, double t2, _) = Tn;
            Vector<double> vr = (P2 + t2 * V2) * (1 / (t2 - t1));
            Vector<double> pr = vr * -t1;
            // Solution is still relative to hailstone 1; round & make absolute
            Vector<long> vAbs = new((long)Math.Round(vr.X), (long)Math.Round(vr.Y), (long)Math.Round(vr.Z));
            Vector<long> pAbs = new((long)Math.Round(pr.X), (long)Math.Round(pr.Y), (long)Math.Round(pr.Z));
            return new Hailstone(pAbs + Ref.Position, vAbs + Ref.Velocity);
        }

        public bool TrySolve(double threshold, int maxIters, out int iters)
        {
            iters = 0;
            try
            {
                InitialGuess();
                while (iters < maxIters)
                {
                    double diff = NextApproximation();
                    if (diff < threshold)
                    {
                        // Close enough
                        break;
                    }
                    iters++;
                }
            }
            catch (DivideByZeroException) { }

            // Validate solution
            (double t1, double t2, double t3) = Tn;
            if (F(t1, t2, t3).SqNorm() > threshold * threshold)
            {
                // F != 0, no solution found
                return false;
            }
            if (Math.Max(Math.Abs(t1 - t2), Math.Abs(t2 - t3)) < threshold)
            {
                // t1 = t2 = t3: root of F, but not the actual solution
                return false;
            }

            // Solution found
            return true;
        }

        public void InitialGuess()
        {
            // Estimate when each stone gets near the origin by dividing initial position by velocity
            // (no way to do this for t1 since the first stone is the reference)
            var t2e = new double[] { P2.X, P2.Y, P2.Z }.Select(Math.Abs).Max()
                / new double[] { 1, V2.X, V2.Y, V2.Z }.Select(Math.Abs).Max();
            var t3e = new double[] { P3.X, P3.Y, P3.Z }.Select(Math.Abs).Max()
                / new double[] { 1, V3.X, V3.Y, V3.Z }.Select(Math.Abs).Max();
            Tn = new(1, t2e, t3e);

            //Tn = new(5, 3, 4); // solution for prompt example (stable point)
        }

        public double NextApproximation()
        {
            // Current approximation
            (double t1, double t2, double t3) = Tn;

            // Solve J(t(n)) * dt = -f(t(n)) for dt (linear system of equations)
            (double jx1, double jy1, double jz1) = DFdt1(t2, t3);
            (double jx2, double jy2, double jz2) = DFdt2(t1, t3);
            (double jx3, double jy3, double jz3) = DFdt3(t1, t2);
            (double fx, double fy, double fz) = F(t1, t2, t3);
            double[] slns = SolveLinear(new List<double[]>
            {
                new double[] { jx1, jx2, jx3, -fx },
                new double[] { jy1, jy2, jy3, -fy },
                new double[] { jz1, jz2, jz3, -fz }
            });

            // New approximation: t(n+1) = t(n) + dt
            t1 += slns[0];
            t2 += slns[1];
            t3 += slns[2];
            Tn = new Vector<double>(t1, t2, t3);

            // Return total difference
            return slns.Select(Math.Abs).Sum();
        }

        private static double[] SolveLinear(List<double[]> rows)
        {
            int numRows = rows.Count;
            int numCols = rows.Min(r => r.Length);
            if (numCols != numRows + 1)
            {
                throw new Exception();
            }

            // https://en.wikipedia.org/wiki/Gaussian_elimination#Pseudocode
            int h = 0;
            int k = 0;
            while (h < numRows && k < numCols)
            {
                // Find the k-th pivot
                int iPivot = h + ArgMax(rows.Skip(h), row => Math.Abs(row[k]));
                double[] pivotRow = rows[iPivot];
                if (pivotRow[k] == 0)
                {
                    // No pivot in this column, pass to next column
                    k++;
                }
                else
                {
                    if (iPivot != h)
                    {
                        // Swap rows
                        rows[iPivot] = rows[h];
                        rows[h] = pivotRow;
                    }
                    // Do for all rows below pivot
                    foreach (double[] row in rows.Skip(h + 1))
                    {
                        double f = row[k] / pivotRow[k];
                        // Fill with zeros the lower part of pivot column
                        row[k] = 0;
                        // Do for all remaining elements in current row
                        for (int j = k + 1; j < numCols; j++)
                        {
                            row[j] -= pivotRow[j] * f;
                        }
                    }
                    // Increase pivot row and column
                    h++;
                    k++;
                }
            }

            // Now row echelon; back-substitute to get solutions
            double[] solutions = Enumerable.Repeat(0d, numRows).ToArray();
            for (int i = numRows - 1; i >= 0; i--)
            {
                double[] row = rows[i];
                double value = row[numCols - 1];
                for (int j = numRows - 1; j > i; j--)
                {
                    value -= row[j] * solutions[j];
                }
                if (row[i] == 0)
                {
                    throw new DivideByZeroException();
                }
                solutions[i] = value / row[i];
            }

            return solutions;
        }

        private static int ArgMax<T>(IEnumerable<T> arr, Func<T,double> fun)
        {
            double max = double.MinValue;
            int iMax = -1;
            int i = 0;
            foreach (T x in arr)
            {
                double val = fun(x);
                if (val > max)
                {
                    iMax = i;
                    max = val;
                }
                i++;
            }
            return iMax;
        }
    }
}
