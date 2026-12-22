# Rebuild the WPF pixel shader using the Windows system HLSL compiler.
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class SvitloShaderCompiler {
    [DllImport("d3dcompiler_47.dll", CallingConvention=CallingConvention.StdCall)]
    public static extern int D3DCompile(byte[] source, UIntPtr length, string name, IntPtr defines,
        IntPtr include, string entry, string target, uint flags, uint flags2, out IntPtr code, out IntPtr errors);
    private delegate IntPtr Pointer(IntPtr self);
    private delegate UIntPtr Size(IntPtr self);
    public static byte[] ReadBlob(IntPtr blob) {
        var table = Marshal.ReadIntPtr(blob);
        var ptr = (Pointer)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(table, 3*IntPtr.Size), typeof(Pointer));
        var size = (Size)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(table, 4*IntPtr.Size), typeof(Size));
        var bytes = new byte[(int)size(blob).ToUInt64()];
        Marshal.Copy(ptr(blob), bytes, 0, bytes.Length);
        return bytes;
    }
}
"@
$source = [IO.File]::ReadAllBytes("$PSScriptRoot/LiquidGlass.hlsl")
$code = $messages = [IntPtr]::Zero
try {
    $result = [SvitloShaderCompiler]::D3DCompile($source, [UIntPtr]::new([uint32]$source.Length), 'LiquidGlass', 0, 0, 'main', 'ps_2_0', 32768, 0, [ref]$code, [ref]$messages)
    if ($messages -ne [IntPtr]::Zero) { Write-Output ([Text.Encoding]::UTF8.GetString([SvitloShaderCompiler]::ReadBlob($messages))) }
    if ($result -lt 0) { throw "Shader compilation failed ($result)" }
    [IO.File]::WriteAllBytes("$PSScriptRoot/LiquidGlass.ps", [SvitloShaderCompiler]::ReadBlob($code))
} finally {
    foreach ($blob in @($code, $messages)) { if ($blob -ne [IntPtr]::Zero) { [void][Runtime.InteropServices.Marshal]::Release($blob) } }
}
