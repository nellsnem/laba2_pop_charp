using System;
using System.Diagnostics;
using System.Threading;

namespace ThreadSumSharp
{
    class Program
    {
        private static readonly int dim = 10000000;
        private static readonly int threadNum = 9;

        
        private readonly int[] arr = new int[dim];
        private readonly Thread[] thread = new Thread[threadNum];

        private int globalMin = int.MaxValue;
        private int globalMinIndex = -1;

        private int finishedCount = 0;
          
        private readonly object lockerForMin = new object();
        private readonly object lockerForCount = new object();

        static void Main(string[] args)
        {
            Program main = new Program();

            main.InitArr();
            Console.WriteLine($"Масив розмiром {dim}, потокiв: {threadNum}");

            Stopwatch sw = Stopwatch.StartNew();

            main.ParallelMin();

            sw.Stop();
            Console.WriteLine($"Мiнiмум: {main.globalMin}, Iндекс: {main.globalMinIndex}");
            Console.WriteLine($"Час виконання: {sw.ElapsedMilliseconds} мс");
            Console.ReadKey();
        }

        private void InitArr()
        {
            Random random = new Random(); 

            for (int i = 0; i < dim; i++)
            {
                arr[i] = random.Next(1, 1000);  
            }

            int specialIndex = random.Next(0, dim);
            arr[specialIndex] = -random.Next(1, 1000);
            Console.WriteLine($"Вiд'ємний елемент вставлено на iндекс {specialIndex}: {arr[specialIndex]}");
        }

         class Bound
        {
            public Bound(int startIndex, int finishIndex)
            {
                StartIndex = startIndex;
                FinishIndex = finishIndex;
            }

            public int StartIndex { get; set; }
            public int FinishIndex { get; set; }
        }

        private void ParallelMin()
        {
            finishedCount = 0;
            globalMin = int.MaxValue;
            globalMinIndex = -1;

            int chunkSize = dim / threadNum;

            for (int t = 0; t < threadNum; t++)
            {
                int start = t * chunkSize;
                int end;  

                if (t == (threadNum - 1))
                {
                     end = dim;  
                }
                else
                {
                    end = start + chunkSize; 
                }

                thread[t] = new Thread(WorkerThread);
                thread[t].Start(new Bound(start, end));
            }

            lock (lockerForCount)
            {
                while (finishedCount < threadNum)
                {
                    Monitor.Wait(lockerForCount);
                }
            }
        }

        private void WorkerThread(object param)
        {
            if (param is Bound bound)
            {
                int localMin = arr[bound.StartIndex];
                int localMinIndex = bound.StartIndex;

                for (int i = bound.StartIndex + 1; i < bound.FinishIndex; i++)
                {
                    if (arr[i] < localMin)
                    {
                        localMin = arr[i];
                        localMinIndex = i;
                    }
                }

                lock (lockerForMin)
                {
                    if (localMin < globalMin)
                    {
                        globalMin = localMin;
                        globalMinIndex = localMinIndex;
                    }
                }
                IncFinishedCount();
            }
        }

        private void IncFinishedCount()
        {
            lock (lockerForCount)
            {
                finishedCount++;
                Monitor.Pulse(lockerForCount);
            }
        }
    }
}