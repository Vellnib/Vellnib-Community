using System.Reflection;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
#if PILOT
[assembly:System.Runtime.InteropServices.Guid("2c6ca92e-197b-44de-a5ac-9aa3c0a9453f")]
#elif SMOKE
[assembly:System.Runtime.InteropServices.Guid("f376beb5-7965-47ec-9cfd-54b5f192c384")]
#else
[assembly:System.Runtime.InteropServices.Guid("e59878ec-9dba-40cc-8cef-7cefc7af9fb7")]
#endif
[assembly:AssemblyVersion("1.2.0.0")]
[assembly:AssemblyFileVersion("1.2.0.0")]
[assembly:AssemblyInformationalVersion("1.2.0")]
[assembly:AssemblyProduct("Vellnib Community")]
[assembly:AssemblyTitle("Vellnib Community")]
[assembly:AssemblyDescription("Markdown 编辑器")]
