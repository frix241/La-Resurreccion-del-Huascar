using System;

namespace LRH.Core
{
    public sealed class MissionDefinition
    {
        private readonly Func<IMissionObjective> objective;
        public int Number { get; }
        public string Title { get; }
        public string Story { get; }
        public string VictoryText { get; }

        internal MissionDefinition(int number, string title, string story, string victoryText,
            Func<IMissionObjective> objective)
        {
            Number = number; Title = title; Story = story; VictoryText = victoryText;
            this.objective = objective;
        }

        public IMissionObjective CreateObjective() => objective();
    }

    public static class Campaign
    {
        private static readonly MissionDefinition[] missions =
        {
            new MissionDefinition(1, "ECOS DEL PACÍFICO",
                "Tras la Guerra del Pacífico, una expedición peruana recupera en secreto al Huáscar. " +
                "En esta historia alternativa, el monitor vuelve al mar para defender las rutas de abastecimiento.\n\n" +
                "Una patrullera enemiga amenaza el paso de un convoy. Intercéptala y destrúyela antes de que se cierre la ventana de operación.",
                "El Huáscar ha vuelto a hacerse oír. La patrullera cayó y el convoy puede iniciar su travesía.",
                () => new EliminateObjective("patrol")),
            new MissionDefinition(2, "CONVOY BAJO FUEGO",
                "La primera victoria revela el regreso del Huáscar. Ahora debe escoltar un convoy con víveres y repuestos " +
                "para los puertos de la costa.\n\n" +
                "Una patrullera y una cañonera intentan hundirlo. Protege al convoy hasta que alcance la salida oriental antes del límite de tiempo.",
                "Los suministros llegaron a salvo. Los vigías localizaron dos baterías que aún bloquean la costa: queda una última operación.",
                () => new EscortObjective("convoy")),
            new MissionDefinition(3, "SILENCIO EN LA COSTA",
                "Con el convoy a salvo, el Huáscar recibe su última orden: abrir una zona marítima estratégica " +
                "para que los suministros sigan llegando.\n\n" +
                "Dos baterías costeras dominan el litoral. Localiza y destruye ambas desde el mar antes de que termine la operación. El futuro del monitor depende de ti.",
                "Las baterías guardan silencio y la ruta vuelve a estar abierta. El Huáscar culmina su regreso como protector de la costa. Fin de esta historia alternativa.",
                () => new EliminateManyObjective("battery1", "battery2"))
        };

        public static MissionDefinition Get(int number)
        {
            if (number < 1 || number > missions.Length) throw new ArgumentOutOfRangeException(nameof(number));
            return missions[number - 1];
        }
    }
}
