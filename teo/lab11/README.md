# Laboratorio 11 · Implementación, experimentación y comunicación

El informe y sus anexos se entregan en la carpeta académica `lab 11/`. La aplicación funcional se abre desde la escena `Assets/_LRH/Scenes/Main.unity` con Unity 6000.6.8f1.

## Verificación

Desde la raíz del repositorio:

```sh
dotnet run --configuration Release --project Tests/CoreChecks/CoreChecks.csproj
python Tools/check_repository.py
dotnet run --configuration Release --project Tools/CombatReportBenchmark/CombatReportBenchmark.csproj -- mediciones-locales.csv
```

En Unity, abrir **Window → General → Test Runner** y ejecutar EditMode y PlayMode en turnos separados. Los resultados de referencia sobre el código funcional en `364a4e8` fueron 40/40 CoreChecks, 30/30 EditMode y 32/32 PlayMode. El [método y las mediciones](../../docs/CAMPANA_MVC_Y_RENDIMIENTO.md) documentan la comparación de los modos síncrono y asíncrono.

## Demostración

En un progreso nuevo, mostrar el briefing de la primera misión, cambiar la dificultad, iniciar, pausar y reanudar. Completar el objetivo para presentar el informe de combate y mostrar la opción de continuar a la segunda misión. Úsese una copia de guardado de demostración previamente preparada si la exposición requiere saltar a otra operación. Los criterios de aceptación y el procedimiento están en el informe académico.

La [licencia MIT](../../LICENSE) corresponde al código original del equipo. Los recursos y las dependencias tienen sus [créditos y licencias](../../docs/creditos_assets.md).
