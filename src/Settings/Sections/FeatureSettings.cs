using ConfigEntryExt;

namespace StackFix.Settings {
	internal static partial class ModSettings {
		public static readonly ConfigEntryExt<bool> BolsteringLanternFixEnabled = new(
			section: "Items",
			name: "Fix Bolstering Lantern",
			previousName: new("General", "Fix Bolstering Lantern"),
			description: Paragraph(
				"Enables Bolstering Lantern tweaks.",
				Vanilla(false)),
			defaultValue: true);

		public static readonly ConfigEntryExt<bool> ChronicExpansionFixEnabled = new(
			section: "Items",
			name: "Fix Chronic Expansion",
			previousName: new("General", "Fix Chronic Expansion"),
			description: Paragraph(
				"Enables Chronic Expansion tweaks.",
				Vanilla(false)),
			defaultValue: true);

		public static readonly ConfigEntryExt<bool> EclipseLiteFixEnabled = new(
			section: "Items",
			name: "Fix Eclipse Lite",
			previousName: new("General", "Fix Eclipse Lite"),
			description: Paragraph(
				"Enables Eclipse Lite tweaks.",
				Vanilla(false)),
			defaultValue: true);

		public static readonly ConfigEntryExt<bool> WarpedEchoFixEnabled = new(
			section: "Items",
			name: "Fix Warped Echo",
			previousName: new("General", "Fix Warped Echo"),
			description: Paragraph(
				"Enables Warped Echo tweaks.",
				Vanilla(false)),
			defaultValue: true);

		public static readonly ConfigEntryExt<bool> BoxOfDynamiteFixEnabled = new(
			section: "Items",
			name: "Fix Box of Dynamite",
			previousName: new("General", "Fix Box of Dynamite"),
			description: Paragraph(
				"Enables Box of Dynamite tweaks.",
				Vanilla(false)),
			defaultValue: true);

		public static readonly ConfigEntryExt<bool> BreachingFinFixEnabled = new(
			section: "Items",
			name: "Fix Breaching Fin",
			previousName: new("General", "Fix Breaching Fin"),
			description: Paragraph(
				"Enables Breaching Fin tweaks.",
				Vanilla(false)),
			defaultValue: true);

		public static readonly ConfigEntryExt<bool> ChanceDollFixEnabled = new(
			section: "Items",
			name: "Fix Chance Doll",
			previousName: new("General", "Fix Chance Doll"),
			description: Paragraph(
				"Enables Chance Doll tweaks.",
				Vanilla(false)),
			defaultValue: true);

		public static readonly ConfigEntryExt<bool> FaradaySpurFixEnabled = new(
			section: "Items",
			name: "Fix Faraday Spur",
			previousName: new("General", "Fix Faraday Spur"),
			description: Paragraph(
				"Enables Faraday Spur tweaks.",
				Vanilla(false)),
			defaultValue: true);

		public static readonly ConfigEntryExt<bool> LuminousShotFixEnabled = new(
			section: "Items",
			name: "Fix Luminous Shot",
			previousName: new("General", "Fix Luminous Shot"),
			description: Paragraph(
				"Enables Luminous Shot tweaks.",
				Vanilla(false)),
			defaultValue: true);

		public static readonly ConfigEntryExt<bool> PrayerBeadsFixEnabled = new(
			section: "Items",
			name: "Fix Prayer Beads",
			previousName: new("General", "Fix Prayer Beads"),
			description: Paragraph(
				"Enables Prayer Beads tweaks.",
				Vanilla(false)),
			defaultValue: true);

		public static readonly ConfigEntryExt<bool> NetworkedSufferingFixEnabled = new(
			section: "Items",
			name: "Fix Networked Suffering",
			previousName: new("General", "Fix Networked Suffering"),
			description: Paragraph(
				"Enables Networked Suffering tweaks.",
				Vanilla(false)),
			defaultValue: true);

		public static readonly ConfigEntryExt<bool> SonorousWhispersFixEnabled = new (
			section: "Items",
			name: "Fix Sonorous Whispers",
			previousName: new("General", "Fix Sonorous Whispers"),
			description: Paragraph(
				"Enables Sonorous Whispers tweaks.",
				Vanilla(false)),
			defaultValue: true);
	}
}
