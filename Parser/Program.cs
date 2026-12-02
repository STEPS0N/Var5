using Common3;
using HtmlAgilityPack;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Parser
{
    internal class Program
    {
        public static float TimeUpdate = 60;
        public static int Month = 60;
        public static string Url = "https://ptpit.ru/?cat=16";
        static List<News> News = new List<News>();

        public static string DebugFile = "debug.txt";
        static Stream FileStream = File.Create(DebugFile);
        static TextWriterTraceListener WriterTraceListener = new TextWriterTraceListener(FileStream);

        static System.Timers.Timer Timer;

        static void Main(string[] args)
        {
            Trace.Listeners.Add(WriterTraceListener);
            Trace.AutoFlush = true;

            Console.Write("Введите частоту обновления новостей: ");
            string timeUpdate = Console.ReadLine();
            if (string.IsNullOrEmpty(timeUpdate) == false)
                TimeUpdate = Convert.ToInt32(timeUpdate);

            Console.Write("Введите период новостей: ");
            string month = Console.ReadLine();
            if (string.IsNullOrEmpty(month) == false)
                Month = Convert.ToInt32(month);

            AsyncGetContent();

            Timer = new System.Timers.Timer(TimeUpdate * 1000);
            Timer.Elapsed += TimerTick;
            Timer.Start();

            StartServer();

            Console.Read();
            Trace.Flush();
        }

        public static void StartServer()
        {
            IPEndPoint EndPoint = new IPEndPoint(
                IPAddress.Parse("127.0.0.1"), 5000);

            Socket sListener = new Socket(
                AddressFamily.InterNetwork,
                SocketType.Stream,
                ProtocolType.Tcp);
            sListener.Bind(EndPoint);
            sListener.Listen(10);

            while (true)
            {
                Socket handler = sListener.Accept();
                byte[] buffer = new byte[10485760];
                int BufferLength = handler.Receive(buffer);
                string Message = Encoding.UTF8.GetString(buffer, 0, BufferLength);
                Command command = JsonConvert.DeserializeObject<Command>(Message);

                if (command.Message == "start")
                {
                    string Response = JsonConvert.SerializeObject(News);
                    buffer = Encoding.UTF8.GetBytes(Response);
                    handler.Send(buffer);
                }
            }
        }

        private static void TimerTick(object? sender, System.Timers.ElapsedEventArgs e) => AsyncGetContent();

        public static async void AsyncGetContent()
        {
            string content = await GetContent();
            ParseContent(content);
        }

        public static async Task<string> GetContent()
        {
            Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": получение контента");
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    string Content = await client.GetStringAsync(Url);
                    Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": контент получен");
                    return Content;
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": ошибка выполнения запроса: " + ex.Message);
                return null;
            }
        }

        public static void ParseContent(string content)
        {
            try
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": выполнение запроса");

                News.Clear();

                var html = new HtmlDocument();
                html.LoadHtml(content);

                var document = html.DocumentNode;

                HtmlNodeCollection ContentNews = document.SelectNodes("//div[contains(@class, 'post type-post status-publish format-standard has-post-thumbnail hentry category-news')]");

                foreach (var ContentNew in ContentNews)
                {
                    string Name = ContentNew.SelectSingleNode("//h2[contains(@class, 'post-title')]").InnerText;
                    string Description = ContentNew.SelectSingleNode("//h2[contains(@class, 'entry')]/p").InnerText;
                    string Date = ContentNew.SelectSingleNode("//span[contains(@class, 'meta-date')]").InnerHtml;
                    string Src = ContentNew.SelectSingleNode("//h2[contains(@class, 'post-title')]").GetAttributeValue("href", "");
                    string SrcImg = ContentNew.SelectSingleNode("//figure[contains(@class, 'wp-block-image size-large')]").GetAttributeValue("src", "");

                    if (!string.IsNullOrEmpty(Src) && Src.StartsWith("/"))
                    {
                        Src = "https://ptpit.ru" + Src;
                    }

                    DateTime DateNew = DateTime.Parse(Date);

                    if (DateNew.Month != Month) continue;

                    News.Add(new Common3.News(
                        Name,
                        Description,
                        DateNew,
                        Src,
                        SrcImg));
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": ошибка парсинга контента: " + ex.Message);
            }
        }
    }
}
