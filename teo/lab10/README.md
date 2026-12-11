# Laboratorio 10 · Formulación, diseño y prototipo MVC

La Resurrección del Huáscar propone una campaña naval ficticia en español para niños interesados en la Guerra del Pacífico. El prototipo ofrece tres misiones con objetivos distintos y permite guardar y recuperar el avance. La evaluación del laboratorio se centra en el funcionamiento de esas capacidades.

El informe del Laboratorio 10 incluye la identificación del equipo, la fecha, el entorno, el commit evaluado y los diagramas del prototipo. Está disponible en [PDF](informe-Lab10.pdf) y [Word](lab10.docx).

El [plan inicial de pruebas](plan_inicial_de_pruebas.csv) y la [matriz de trazabilidad](trazabilidad_inicial.csv) permiten revisar el flujo junto al código. El plan distingue las condiciones del prototipo de los resultados registrados en el Lab 11.

## Incremento reproducible

1. Abrir el proyecto con Unity 6000.6.8f1 y cargar `Assets/_LRH/Scenes/Main.unity`.
2. Pulsar **Play**. Seleccionar **Ecos del Pacífico** y cambiar la dificultad en la introducción.
3. Pulsar **Iniciar misión**, resolver el objetivo y comprobar que la primera victoria permite continuar a **Convoy bajo fuego**.

La vista `GameUi` emite solicitudes de campaña. El controlador `GameRoot` consulta a `Progress` y `Campaign`, crea la misión y presenta su resultado. Los [detalles del flujo](../../docs/CAMPANA_MVC_Y_RENDIMIENTO.md) enlazan su implementación y las pruebas.

El entorno del prototipo usa Unity para importar, compilar y ejecutar el juego. El proyecto `Tests/CoreChecks/CoreChecks.csproj` permite verificar `LRH.Core` con .NET 10 sin abrir Unity.

La separación del flujo de campaña está en `951015f`. La revisión funcional verificada en Unity es [`364a4e8`](https://github.com/frix241/La-Resurreccion-del-Huascar/commit/364a4e846cd9fe13ab3b4c64130f78a3674407b5).
