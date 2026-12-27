using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

using NUnit.Framework;



[assembly: AssemblyTitle("Robbiblubber.Localization.Controls.Eto.UnitTests")]
[assembly: AssemblyDescription("robbiblubber.org Localization Controls Library for Eto.Forms Unit Tests")]
[assembly: AssemblyConfiguration("")]

[assembly: ComVisible(false)]

[assembly: Guid("DB142A34-51CE-4828-B246-D0E6CD5673AE")]

#if WINDOWS
// WPF controls can be created on an STA thread only. All tests use the same one, see TestPlatform. NUnit skips the tests if the
// attribute is set on other systems.
[assembly: Apartment(ApartmentState.STA)]
#endif
