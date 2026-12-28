using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjektEkonometria
{
    /// <summary>Dobór zmiennych i estymacja modelu liniowego metodą najmniejszych kwadratów.</summary>
    public class RegressionModel
    {
        public double[] CorrelationWithY { get; private set; }
        public double[,] Correlation { get; private set; }
        public double CriticalValue { get; private set; }
        public int[] Selected { get; private set; }
        /// <summary>Parametry w kolejności zmiennych z Selected, na końcu wyraz wolny.</summary>
        public double[] Coefficients { get; private set; }
        public double[] StandardErrors { get; private set; }
        public double[] Fitted { get; private set; }
        public double R2 { get; private set; }
        public double ResidualStdDev { get; private set; }
        public double VariationPercent { get; private set; }

        /// <param name="x">Kolumny zmiennych objaśniających (dokładnie cztery).</param>
        public static RegressionModel Fit(double[][] x, double[] y)
        {
            if (x.Length != 4 || x.Any(column => column.Length != y.Length))
                throw new ArgumentException("Potrzebne są 4 zmienne X o tej samej długości co Y.");

            var model = new RegressionModel
            {
                CorrelationWithY = x.Select(column => Pearson(column, y)).ToArray(),
                Correlation = new double[4, 4]
            };
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                    model.Correlation[i, j] = Pearson(x[i], x[j]);

            model.SelectVariables();
            model.Estimate(x, y);
            return model;
        }

        private void SelectVariables()
        {
            var range = Enumerable.Range(0, 4).ToArray();
            // r* = najmniejsza z największych (poza przekątną) wartości w kolumnach
            CriticalValue = range.Min(j => range.Where(i => i != j).Max(i => Correlation[i, j]));
            double threshold = Math.Abs(CriticalValue);
            var links = range.Select(i => range.Count(j => Math.Abs(Correlation[i, j]) > threshold)).ToArray();

            // Reguła przeniesiona 1:1 z pierwotnego kodu.
            var selected = new List<int>();
            if (links[0] > links[1]) selected.Add(0);
            if (links[1] > links[2]) selected.Add(1);
            if (links[2] >= links[3]) selected.AddRange(new[] { 2, 3 });
            if (selected.Count == 0)
                throw new InvalidOperationException("Reguła doboru nie wybrała żadnej zmiennej.");
            Selected = selected.ToArray();
        }

        private void Estimate(double[][] x, double[] y)
        {
            int n = y.Length, p = Selected.Length + 1;
            if (n <= p) throw new ArgumentException("Za mało obserwacji.");
            Func<int, int, double> design = (row, col) => col < Selected.Length ? x[Selected[col]][row] : 1.0;

            var xtx = new double[p, p];
            var xty = new double[p];
            for (int row = 0; row < n; row++)
                for (int i = 0; i < p; i++)
                {
                    xty[i] += design(row, i) * y[row];
                    for (int j = 0; j < p; j++) xtx[i, j] += design(row, i) * design(row, j);
                }

            var inverse = Invert(xtx);
            Coefficients = Enumerable.Range(0, p)
                .Select(i => Enumerable.Range(0, p).Sum(j => inverse[i, j] * xty[j])).ToArray();
            Fitted = Enumerable.Range(0, n)
                .Select(row => Enumerable.Range(0, p).Sum(i => design(row, i) * Coefficients[i])).ToArray();

            double mean = y.Average();
            double sse = y.Zip(Fitted, (a, b) => (a - b) * (a - b)).Sum();
            double sst = y.Sum(v => (v - mean) * (v - mean));
            double variance = sse / (n - p);
            R2 = 1 - sse / sst;
            ResidualStdDev = Math.Sqrt(variance);
            VariationPercent = 100 * ResidualStdDev / mean;
            StandardErrors = Enumerable.Range(0, p).Select(i => Math.Sqrt(variance * inverse[i, i])).ToArray();
        }

        private static double Pearson(double[] a, double[] b)
        {
            double meanA = a.Average(), meanB = b.Average();
            double cov = a.Zip(b, (u, v) => (u - meanA) * (v - meanB)).Sum();
            return cov / Math.Sqrt(a.Sum(u => (u - meanA) * (u - meanA)) * b.Sum(v => (v - meanB) * (v - meanB)));
        }

        /// <summary>Odwracanie macierzy metodą Gaussa-Jordana.</summary>
        private static double[,] Invert(double[,] source)
        {
            int n = source.GetLength(0);
            var a = (double[,])source.Clone();
            var inv = new double[n, n];
            for (int i = 0; i < n; i++) inv[i, i] = 1;

            for (int col = 0; col < n; col++)
            {
                int pivot = Enumerable.Range(col, n - col).OrderByDescending(r => Math.Abs(a[r, col])).First();
                if (Math.Abs(a[pivot, col]) < 1e-12)
                    throw new InvalidOperationException("Macierz osobliwa – zmienne są współliniowe.");
                for (int k = 0; k < n; k++)
                {
                    double t = a[col, k]; a[col, k] = a[pivot, k]; a[pivot, k] = t;
                    t = inv[col, k]; inv[col, k] = inv[pivot, k]; inv[pivot, k] = t;
                }
                double d = a[col, col];
                for (int k = 0; k < n; k++) { a[col, k] /= d; inv[col, k] /= d; }
                for (int r = 0; r < n; r++)
                {
                    if (r == col) continue;
                    double f = a[r, col];
                    for (int k = 0; k < n; k++) { a[r, k] -= f * a[col, k]; inv[r, k] -= f * inv[col, k]; }
                }
            }
            return inv;
        }
    }
}
