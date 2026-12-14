# Migración de Dyxen a .NET 10

## Resultado

Dyxen, Controls y Backend compilan con `net10.0-windows`. TileOptimizer compila para `net48` y `net10.0-windows`. Se retiraron Asar, el editor experimental, Scintilla y los recursos del analizador. El código de origen de un proyecto `.dyz` se guarda internamente y sigue alimentando la generación de ASM.

Validé la lectura, el guardado y la reapertura de un archivo de prueba generado con el backend anterior en .NET Framework. En .NET 10, la pose 0 de EyeRock conservó un tile de 16×16, dos de 8×8 y 192 bytes de salida. También comprobé la creación del formulario principal con tres pestañas y la generación de la rutina de dibujo desde la plantilla. ClickOnce queda pendiente de validación. El proyecto suprime WFO1000 para conservar la serialización de los diseñadores heredados.

Dyxen, Controls y Backend están en .NET Framework 4.8 con proyectos MSBuild clásicos. El proyecto hermano TileOptimizer también apunta a `net48` y declara una referencia COM a System.Drawing. El equipo ya tiene el SDK de .NET 10 y el runtime de Windows Desktop.

## Antes

```xml
<Project ToolsVersion="15.0" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <PropertyGroup>
    <TargetFrameworkVersion>v4.8</TargetFrameworkVersion>
  </PropertyGroup>
</Project>
```

## Después

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
  </PropertyGroup>
</Project>
```

1. Convertir los tres proyectos al formato SDK y conservar inicialmente las listas explícitas de fuentes y recursos. Hay archivos como `testwindow.cs` y `testwindows.cs` en la misma carpeta. Mantener esas listas evita incluir formularios antiguos por accidente. Preservar los recursos, el manifiesto, las referencias entre proyectos y las rutas de salida de ASM y Asar.
2. Agregar un destino .NET 10 a TileOptimizer. Mantener `net48` si hay consumidores fuera de Dyxen. En el destino nuevo, reemplazar la referencia COM por las referencias modernas de Windows Desktop.
3. Revisar la compatibilidad de ScintillaNET y su menú de autocompletado mediante un arranque real. Revisar también qué referencias antiguas del runtime se pueden quitar y la arquitectura de la DLL nativa de Asar.
4. Conservar el formato `.dyz`, que ya usa `XmlSerializer`. Verificar que un archivo existente abra, guarde y vuelva a cargar. Compilar en Release y probar la interfaz, el editor ASM y la importación/exportación de la pose 0 de EyeRock. La prueba debe conservar la cobertura de 192 bytes con cupo de dos 8×8.

La primera entrega sería la compilación de escritorio en .NET 10. La publicación con ClickOnce se puede validar aparte, ya que el proyecto actual conserva parámetros de publicación heredados. [Guía de migración de WinForms de Microsoft](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/migration/)
