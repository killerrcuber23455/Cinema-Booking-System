// checks the app makes no calls into windows dlls, so it only uses .NET (owner: divyesh)
using System.Reflection;
using CinemaBooking.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests;

[TestClass]
public class NoWindowsApiTests
{
    //every method in the app is checked, a DllImport method is marked as a pinvoke method
    [TestMethod]
    public void AppHasNoDllImportMethods()
    {
        Assembly app = typeof(AppFonts).Assembly;
        string found = "";

        foreach (System.Type type in app.GetTypes())
        {
            MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic
                | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            foreach (MethodInfo method in methods)
            {
                if ((method.Attributes & MethodAttributes.PinvokeImpl) != 0)
                {
                    found += type.Name + "." + method.Name + " ";
                }
            }
        }

        Assert.AreEqual("", found, "these methods call a windows dll: " + found);
    }

    //the fonts still load without the windows call
    [TestMethod]
    public void FontsStillMakeAFont()
    {
        using System.Drawing.Font font = AppFonts.Regular(12f);
        Assert.IsNotNull(font);
        Assert.AreEqual(12f, font.Size);
    }
}
