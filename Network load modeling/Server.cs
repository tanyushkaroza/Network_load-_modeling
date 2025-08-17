using System;
using System.Threading;
using System.Threading.Tasks;

namespace NetworkLoadModeling
{
    public class Server
    {
        private readonly Channel _channel;       //Канал связи
        private readonly Random _random = new();//Генератор случайных чисел для моделирования задержек

        //Конструктор
        public Server(Channel channel)
        {
            _channel = channel;
        }

        /* Метод ProcessRequestAsync модулирует время обработки по экспоненциальному распределению
         со средним значением ~125 мс и ограничением от 50 до 500 мс */
        public async Task<byte[]> ProcessRequestAsync(byte[] request,       //входящий запрос в виде массива байт
                                                      CancellationToken ct)//токен для контроля отмены
        {
            //λ = 1/mean
            double lambda = 1.0 / 125;

            // Нахождение времени обработки processingTime по формула: -ln(1 - U)/λ, где U - случайное число в интервале [0,1), λ = 1/mean
            int processingTime = (int)(-Math.Log(1 - _random.NextDouble()) / lambda);

            // Ограничение времени обработки в диапазоне [50, 500] мс
            processingTime = Math.Clamp(processingTime, 50, 500);

            Console.WriteLine($"Сервер обрабатывает запрос ({processingTime} мс)");

            // Имитация обработки запроса с заданной задержкой
            await Task.Delay(processingTime, ct);

            // Возвращаем копию исходного запроса, чтобы избежать модификации исходных данных
            return (byte[])request.Clone();
        }
    }
}