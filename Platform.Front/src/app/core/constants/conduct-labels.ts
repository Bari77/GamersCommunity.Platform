import { ConductLabels } from "@gamerscommunity-dev/gc-ui";

/** Translations of the dialog that asks which rule a content breaks. */
export function conductLabels(): ConductLabels {
    return {
        rules: {
            harassment: $localize`:@@core.conduct.rules.harassment:Insults, threats or harassment`,
            hate: $localize`:@@core.conduct.rules.hate:Hateful or discriminatory content`,
            sexual: $localize`:@@core.conduct.rules.sexual:Sexual content or danger for a minor`,
            privacy: $localize`:@@core.conduct.rules.privacy:Private information`,
            spam: $localize`:@@core.conduct.rules.spam:Spam, scam or advertising`,
            cheating: $localize`:@@core.conduct.rules.cheating:Cheating or account selling`,
            rights: $localize`:@@core.conduct.rules.rights:Stolen content or identity`,
            illegal: $localize`:@@core.conduct.rules.illegal:Other illegal content`,
        },
        report: {
            heading: $localize`:@@core.conduct.report.heading:Report this player`,
            ruleLegend: $localize`:@@core.conduct.report.ruleLegend:What is the problem?`,
            textLabel: $localize`:@@core.conduct.report.textLabel:Details, at least 8 characters`,
            textHint: $localize`:@@core.conduct.report.textHint:By sending this, you confirm in good faith that it is accurate. The reported person is not told who you are.`,
            submit: $localize`:@@core.conduct.report.submit:Send the report`,
        },
        removal: {
            heading: $localize`:@@core.conduct.removal.heading:Delete this content`,
            ruleLegend: $localize`:@@core.conduct.removal.ruleLegend:Broken rule`,
            textLabel: $localize`:@@core.conduct.removal.textLabel:Explanation for the author`,
            textHint: $localize`:@@core.conduct.removal.textHint:The author will read this text. Do not name the person who reported the content.`,
            submit: $localize`:@@core.conduct.removal.submit:Delete and tell the author`,
        },
        cancel: $localize`:@@core.conduct.cancel:Cancel`,
    };
}
