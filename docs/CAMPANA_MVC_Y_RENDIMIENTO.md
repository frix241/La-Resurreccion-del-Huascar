# Flujo MVC de campaña y rendimiento del informe de combate

## Vista, controlador y modelo

| Papel | Código | Responsabilidad |
| --- | --- | --- |
| Vista | [`GameUi`](../Assets/_LRH/Scripts/Runtime/GameUi.cs) | Dibuja menú, introducción, HUD y resultado. Sus botones de campaña emiten solicitudes de vista previa, dificultad, inicio, reintento y regreso al menú. |
| Controlador | [`GameRoot`](../Assets/_LRH/Scripts/Runtime/GameRoot.cs) | Atiende las solicitudes, verifica acceso, aplica la dificultad, crea la partida y decide qué mostrar y cuándo guardar. |
| Modelo | [`Campaign`](../Assets/_LRH/Scripts/Core/Campaign.cs), [`Mission`](../Assets/_LRH/Scripts/Core/Mission.cs) y [`Progress`](../Assets/_LRH/Scripts/Core/Progress.cs) | Define operaciones, resuelve objetivos y controla el desbloqueo sin depender de Unity. |

1. Al seleccionar una misión, la vista emite su número. El controlador consulta `Progress.CanPlay` y le entrega la definición de la misión y la dificultad seleccionada para renderizar la introducción.
2. La confirmación de inicio vuelve a comprobar el acceso y crea un objetivo nuevo. Cambiar la dificultad en la introducción actualiza la vista sin iniciar el escenario.
3. Al resolver la misión, el controlador recibe `Mission.Finished`. En victoria, actualiza y guarda el progreso. La vista recibe el resultado y la siguiente misión cuando corresponde.

Antes del cambio, los botones llamaban directamente a los métodos de campaña de `GameRoot` y la vista decidía cómo volver a mostrar la introducción y cuándo ofrecer una misión siguiente. La suscripción a los eventos se establece al crear la vista y se retira al destruir el controlador. Esta separación abarca la navegación de campaña. El HUD conserva sus lecturas de posición, tiempo, audio y cámara de la escena.

La prueba PlayMode `Victory_UsesOwnBackgroundAndContinueStartsUnlockedMission` recorre el botón del menú, la introducción, el botón de inicio, la victoria, el guardado y la continuación a la segunda misión. Para ejecutarla, abre Unity Test Runner, selecciona **PlayMode** y busca ese caso. `DifficultyButtons_StartSelectedModeWithMatchingHudAndEnemyHealth` comprueba que elegir dificultad no inicia la simulación. Consulta el [archivo de pruebas PlayMode](../Assets/_LRH/Tests/PlayMode/MissionPlayTests.cs) para los casos de derrota y reintento.

En Unity 6000.6.8f1, la ejecución de referencia sobre `364a4e8` aprobó 30 casos EditMode y 32 PlayMode. La [cobertura por escenario](../teo/lab11/evidencia/cobertura_por_escenario.csv) relaciona las tres misiones con casos del editor.

## Captura y cancelación del informe

Antes, `GameRoot` convertía su lista de eventos en un arreglo y `CombatReporter` clonaba ese arreglo. Ahora `AnalyzeAsync` recibe la lista y toma una sola captura antes de programar la tarea. La lista permanece en el hilo de Unity y el trabajador procesa su arreglo privado. La cancelación se verifica dentro del cálculo y el controlador comprueba la identidad de la misión antes de presentar el resultado. El análisis síncrono y el asíncrono comparten las reglas de agregación y desempate.

`CoreChecks` pasó 40 de 40 comprobaciones. Cubre la cancelación, la modificación del arreglo y de la lista originales después de solicitar el informe, y la igualdad entre los modos. El cambio elimina una asignación de arreglo y una copia completa por informe con eventos. El experimento siguiente compara la latencia de los dos modos actuales. La medición aislada de asignaciones se describe al final.

## Experimento reproducible

Desde la raíz del repositorio, con el SDK de .NET 10 o posterior:

```sh
dotnet run --configuration Release --project Tools/CombatReportBenchmark/CombatReportBenchmark.csproj -- mediciones-locales.csv
```

El [programa](../Tools/CombatReportBenchmark/Program.cs) usa el código real de `CombatReporter`. Genera listas deterministas de 128, 4 096, 65 536 y 524 288 eventos sintéticos, con cinco fuentes y daño entre 1 y 30. Por tamaño realiza 16 pares de calentamiento y 80 pares medidos. Alterna el orden de los modos dentro de cada par. Excluye la generación de datos y la escritura del CSV del intervalo medido. Compila en Release y desactiva la compilación por niveles del JIT para reducir cambios de optimización a mitad de la sesión.

- **Solicitud** mide cuánto tarda la llamada inicial en devolver el control. Para el modo síncrono incluye el cálculo. Para el asíncrono incluye capturar los datos y programar la tarea.
- **Total** mide desde la llamada inicial hasta disponer del informe. Incluye el acceso al resultado de la tarea en el modo asíncrono.
- **Exactitud** compara daño total, entidades destruidas y fuente con más impactos. Una diferencia termina el programa con error.

### Resultados registrados

Windows x64, Intel Core i7-12700F, 20 procesadores lógicos disponibles y .NET 10.0.15. Los **320 pares medidos** produjeron informes iguales. La [tabla de mediciones](mediciones-informe-combate.csv) contiene las 640 observaciones. Tiempos en microsegundos.

| Eventos | Solicitud síncrona p50 / p95 | Solicitud asíncrona p50 / p95 | Total síncrono p50 / p95 | Total asíncrono p50 / p95 |
| ---: | ---: | ---: | ---: | ---: |
| 128 | 4,000 / 4,700 | 0,300 / 4,000 | 4,000 / 4,700 | 5,900 / 16,600 |
| 4 096 | 123,000 / 128,400 | 19,700 / 30,400 | 123,000 / 128,400 | 143,750 / 157,000 |
| 65 536 | 1 957,000 / 2 000,500 | 139,750 / 403,200 | 1 957,000 / 2 000,500 | 1 870,750 / 2 127,300 |
| 524 288 | 15 817,650 / 50 112,500 | 1 591,050 / 2 549,600 | 15 817,650 / 50 112,500 | 15 737,800 / 52 391,300 |

La llamada asíncrona devolvió antes el control en las cuatro cargas. Con 4 096 eventos, su mediana de solicitud fue de unos 20 µs y el resultado estuvo listo en unos 144 µs. El modo síncrono entregó el resultado en unos 123 µs, ocupando la llamada durante ese tiempo. En las dos cargas grandes, las medianas totales quedaron cerca y el p95 asíncrono fue mayor. Los datos sustentan una reducción del tiempo ocupado por la llamada inicial. La variación en el tiempo total impide fijar un umbral universal.

La [réplica](../teo/lab11/evidencia/mediciones-replica.csv) mantuvo la coincidencia en los 320 pares y la mediana de solicitud asíncrona fue menor en los cuatro tamaños. La comparación se realiza fuera del motor con eventos generados por el programa. El análisis de fotogramas requiere medir el rendimiento dentro de Unity.

## Asignaciones de la captura de eventos

```sh
dotnet run --configuration Release --project Tools/CombatCaptureBenchmark/CombatCaptureBenchmark.csproj -- asignaciones-locales.csv
```

El programa recrea las operaciones de captura anterior y actual con el tipo real `CombatEvent`. Usa `GC.GetAllocatedBytesForCurrentThread()` para medir los bytes asignados en el hilo de la captura. Por tamaño ejecuta 16 pares de calentamiento, 32 pares medidos y alterna el orden. La medición abarca la copia. La programación de la tarea, la generación del informe y la memoria total de Unity quedan fuera de esa ventana.

En las cuatro cargas la mediana se redujo cerca de la mitad. Con 4 096 eventos pasó de 131 120 bytes con dos copias a 65 560 bytes con una. [Datos de asignaciones](../teo/lab11/evidencia/asignaciones-captura.csv)
