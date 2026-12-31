using System.Runtime.ExceptionServices;

namespace MyStats.App.Tests;

/// <summary>
/// WPF öğeleri yalnızca STA türündeki bir iş parçacığında (thread) oluşturulabilir, xUnit'inkiler öyle değildir.
/// </summary>
public static class Sta
{
    public static void Run(Action test)
    {
        Exception? error = null;
        Thread thread = new(() => error = Record.Exception(test));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        // Hatayı kendi satır numaralarıyla yeniden fırlatır.
        if (error != null)
        {
            ExceptionDispatchInfo.Throw(error);
        }
    }
}
