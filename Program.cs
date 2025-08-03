using DSCApp;
using System.Net;

class Program
{
    static void Main()
    {
        try
        {
            HttpListener listener = new HttpListener();
            // Call the listener
            ServerListener serverListener = new ServerListener(listener);
            serverListener.StartServer();
            
        }
        catch (Exception ex)
        {
            System.Console.WriteLine("Server not starting: ", ex.ToString());
        }
    }
}