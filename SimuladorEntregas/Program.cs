using System;
using System.Diagnostics;
using System.Threading.Tasks;

class Program
{
    static void Main()
    {
        Console.WriteLine("=============================================");
        Console.WriteLine("===|   Simulador de tiempos de entrega   |===");
        Console.WriteLine("=============================================");
        Console.WriteLine($"\nProcesador: {Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")}");
        Console.WriteLine($"Nucleos logicos: {Environment.ProcessorCount}");

        int[] cantidades = { 10000, 100000, 1000000 };

        // Generar todos los escenarios antes de medir
        int[,] escenarios = GenerarEscenarios(1000000);

        foreach (int cantidad in cantidades)
        {
            Console.WriteLine($"\n===|     Simulaciones: {cantidad:N0}     |===");

            // Calentamiento
            ProcesarSecuencial(escenarios, cantidad);
            ProcesarParalelo(escenarios, cantidad);

            double[] tiemposSecuenciales = new double[5];
            double[] tiemposParalelos = new double[5];

            Estadisticas resultadoSecuencial = null;
            Estadisticas resultadoParalelo = null;

            // Cinco mediciones secuenciales
            for (int i = 0; i < 5; i++)
            {
                Stopwatch reloj = Stopwatch.StartNew();

                resultadoSecuencial = ProcesarSecuencial(escenarios, cantidad);

                reloj.Stop();

                tiemposSecuenciales[i] = reloj.Elapsed.TotalMilliseconds;
            }

            // Cinco mediciones paralelas
            for (int i = 0; i < 5; i++)
            {
                Stopwatch reloj = Stopwatch.StartNew();

                resultadoParalelo = ProcesarParalelo(escenarios, cantidad);

                reloj.Stop();

                tiemposParalelos[i] = reloj.Elapsed.TotalMilliseconds;
            }

            // Calcular medianas
            double medianaSecuencial = CalcularMediana(tiemposSecuenciales);
            double medianaParalela = CalcularMediana(tiemposParalelos);

            double speedup = medianaParalela > 0 ? medianaSecuencial / medianaParalela : 0;

            // Mostrar resultados
            MostrarResultados($"Secuencial",resultadoSecuencial);
            MostrarResultados($"Paralelo", resultadoParalelo);

            // Validacion
            bool validar = ValidarResultados(resultadoSecuencial, resultadoParalelo);

            Console.WriteLine("\nValidacion");
            Console.WriteLine("--------------------------------");
            Console.WriteLine($"Resultados coinciden: {validar}");

            Console.WriteLine("\nMediciones secuenciales");
            Console.WriteLine("--------------------------------");
            for (int i = 0; i < 5; i++)
                Console.WriteLine($"Ejecucion {i + 1}: {tiemposSecuenciales[i]:F3} ms");

            Console.WriteLine("\nMediciones paralelas");
            Console.WriteLine("--------------------------------");
            for (int i = 0; i < 5; i++)
                Console.WriteLine($"Ejecucion {i + 1}: {tiemposParalelos[i]:F3} ms");

            Console.WriteLine("\nRendimiento");
            Console.WriteLine("--------------------------------");
            Console.WriteLine($"Mediana secuencial: {medianaSecuencial:F3} ms");
            Console.WriteLine($"Mediana paralela: {medianaParalela:F3} ms");
            Console.WriteLine($"Speedup: {speedup:F2}x");

            if (speedup > 1)
                Console.WriteLine("La version paralela fue mas rapida.");
            else if (speedup < 1)
                Console.WriteLine("La version secuencial fue mas rapida.");
            else
                Console.WriteLine("Ambas versiones tuvieron el mismo rendimiento.");

            Console.WriteLine("\n");
        }

        Console.WriteLine("\nSimulacion finalizada. :)");
    }

    // Genera escenarios reproducibles
    static int[,] GenerarEscenarios(int cantidad)
    {
        int[,] escenarios = new int[cantidad, 3];

        for (int i = 0; i < cantidad; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                uint valor = (uint)i * 374761393u
                           + (uint)j * 668265263u
                           + 12345u;

                valor = (valor ^ (valor >> 13)) * 1274126177u;
                valor ^= valor >> 16;

                escenarios[i, j] = (int)(valor % 100);
            }
        }

        return escenarios;
    }

    // Calcula el tiempo de un tramo en segundos
    static int CalcularTiempoTramo(int tiempoBase, int trafico)
    {
        if (trafico >= 90)
            return tiempoBase * 2;

        if (trafico >= 60)
            return tiempoBase * 3 / 2;

        return tiempoBase;
    }

    // Procesamiento secuencial
    static Estadisticas ProcesarSecuencial(int[,] escenarios, int cantidad)
    {
        Estadisticas resultado = new Estadisticas();

        for (int i = 0; i < cantidad; i++)
        {
            int tiempo1 = CalcularTiempoTramo(480, escenarios[i, 0]);
            int tiempo2 = CalcularTiempoTramo(720, escenarios[i, 1]);
            int tiempo3 = CalcularTiempoTramo(300, escenarios[i, 2]);

            int total = tiempo1 + tiempo2 + tiempo3;

            resultado.Agregar(total);
        }

        return resultado;
    }

    // Procesamiento paralelo con acumuladores locales
    static Estadisticas ProcesarParalelo(int[,] escenarios, int cantidad)
    {
        Estadisticas resultadoGlobal = new Estadisticas();

        object bloqueo = new object();

        Parallel.For<Estadisticas>(0, cantidad, () => new Estadisticas(),

            (i, estado, acumuladorLocal) =>
            {
                int tiempo1 = CalcularTiempoTramo(480, escenarios[i, 0]);
                int tiempo2 = CalcularTiempoTramo(720, escenarios[i, 1]);
                int tiempo3 = CalcularTiempoTramo(300, escenarios[i, 2]);

                int total = tiempo1 + tiempo2 + tiempo3;

                acumuladorLocal.Agregar(total);

                return acumuladorLocal;
            },

            acumuladorLocal =>
            {
                lock (bloqueo)
                {
                    resultadoGlobal.Combinar(acumuladorLocal);
                }
            }
        );

        return resultadoGlobal;
    }

    // Calcular mediana
    static double CalcularMediana(double[] tiempos)
    {
        double[] copia = (double[])tiempos.Clone();
        Array.Sort(copia);

        int medio = copia.Length / 2;

        if (copia.Length % 2 == 0)
            return (copia[medio - 1] + copia[medio]) / 2.0;

        return copia[medio];
    }

    // Comparar los resultados
    static bool ValidarResultados(Estadisticas secuencial, Estadisticas paralelo)
    {
        return secuencial.Cantidad == paralelo.Cantidad
            && secuencial.SumaSegundos == paralelo.SumaSegundos
            && secuencial.Minimo == paralelo.Minimo
            && secuencial.Maximo == paralelo.Maximo
            && secuencial.Hasta30Minutos == paralelo.Hasta30Minutos
            && secuencial.Mas45Minutos == paralelo.Mas45Minutos;
    }

    // Mostrar estadisticas
    static void MostrarResultados(string titulo, Estadisticas resultado)
    {
        double promedio = resultado.SumaSegundos / (double)resultado.Cantidad;

        double porcentaje30 = resultado.Hasta30Minutos * 100.0 / resultado.Cantidad;

        double porcentaje45 = resultado.Mas45Minutos * 100.0 / resultado.Cantidad;

        Console.WriteLine($"\nResultados {titulo}");
        Console.WriteLine($"----------------------------------");
        Console.WriteLine($"Cantidad: {resultado.Cantidad:N0}");
        Console.WriteLine($"Suma de segundos: {resultado.SumaSegundos:N0}");
        Console.WriteLine($"Minimo: {resultado.Minimo} segundos");
        Console.WriteLine($"Maximo: {resultado.Maximo} segundos");
        Console.WriteLine($"Promedio: {promedio / 60.0:F2} minutos");
        Console.WriteLine($"Hasta 30 minutos: {resultado.Hasta30Minutos:N0} ({porcentaje30:F2}%)");
        Console.WriteLine($"Mas de 45 minutos: {resultado.Mas45Minutos:N0} ({porcentaje45:F2}%)");
    }
}

// Clase para almacenar y combinar estadisticas
class Estadisticas
{
    public int Cantidad { get; private set; }
    public long SumaSegundos { get; private set; }
    public int Minimo { get; private set; } = int.MaxValue;
    public int Maximo { get; private set; } = int.MinValue;
    public int Hasta30Minutos { get; private set; }
    public int Mas45Minutos { get; private set; }

    public void Agregar(int tiempo)
    {
        Cantidad++;
        SumaSegundos += tiempo;

        if (tiempo < Minimo)
            Minimo = tiempo;

        if (tiempo > Maximo)
            Maximo = tiempo;

        if (tiempo <= 1800)
            Hasta30Minutos++;

        if (tiempo > 2700)
            Mas45Minutos++;
    }

    public void Combinar(Estadisticas otra)
    {
        Cantidad += otra.Cantidad;
        SumaSegundos += otra.SumaSegundos;

        if (otra.Minimo < Minimo)
            Minimo = otra.Minimo;

        if (otra.Maximo > Maximo)
            Maximo = otra.Maximo;

        Hasta30Minutos += otra.Hasta30Minutos;
        Mas45Minutos += otra.Mas45Minutos;
    }
}