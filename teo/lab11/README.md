# Laboratorio 11 · Implementación, experimentación y comunicación

El informe del Laboratorio 11 identifica al equipo, la fecha, el entorno y el commit evaluado. Describe el método, los resultados y las limitaciones. Está disponible en [PDF](informe-Lab11.pdf) y [Word](lab11.docx). El manual y la memoria forman parte del paquete académico.

La aplicación se abre desde `Assets/_LRH/Scenes/Main.unity` con Unity 6000.6.8f1. Los niños interesados en el tema son el público previsto y la evaluación realizada comprueba el funcionamiento del prototipo.

## Verificación

Desde la raíz del repositorio:

```sh
dotnet run --configuration Release --project Tests/CoreChecks/CoreChecks.csproj
python Tools/check_repository.py
dotnet run --configuration Release --project Tools/CombatReportBenchmark/CombatReportBenchmark.csproj -- mediciones-locales.csv
dotnet run --configuration Release --project Tools/CombatCaptureBenchmark/CombatCaptureBenchmark.csproj -- asignaciones-locales.csv
```

En Unity, abre **Window → General → Test Runner** y ejecuta EditMode y PlayMode por separado. Los resultados sobre el código funcional en [`364a4e8`](https://github.com/frix241/La-Resurreccion-del-Huascar/commit/364a4e846cd9fe13ab3b4c64130f78a3674407b5) fueron 40/40 CoreChecks, 30/30 EditMode y 32/32 PlayMode. La etiqueta `v1.0.0` identifica el corte académico del juego. [Unity Test Framework 1.8](https://docs.unity3d.com/Packages/com.unity.test-framework@1.8/manual/index.html)

## Evidencias

- [Trazabilidad final](evidencia/trazabilidad_final.csv) y [cobertura de las tres misiones](evidencia/cobertura_por_escenario.csv).
- [Método y mediciones de referencia](../../docs/CAMPANA_MVC_Y_RENDIMIENTO.md) y [réplica de latencia](evidencia/mediciones-replica.csv).
- [Asignaciones aisladas de la captura de eventos](evidencia/asignaciones-captura.csv).

La [licencia MIT](../../LICENSE) corresponde al código original del equipo. Los recursos y las dependencias tienen sus [créditos y licencias](../../docs/creditos_assets.md).
