import { computed, inject, Injectable, signal } from "@angular/core";
import { firstValueFrom } from "rxjs";
import { StaffUserDetail } from "../models/staff-user-detail.model";
import { SanctionsService } from "../services/sanctions.service";
import { StaffUsersService } from "../services/staff-users.service";
import { UserRolesService } from "../services/user-roles.service";

@Injectable()
export class StaffUserDetailStore {
    public readonly detail = computed(() => this.$detail());
    public readonly loading = computed(() => this.$loading());
    public readonly busy = computed(() => this.$busy());

    private readonly users = inject(StaffUsersService);
    private readonly sanctions = inject(SanctionsService);
    private readonly roles = inject(UserRolesService);

    private readonly $detail = signal<StaffUserDetail | null>(null);
    private readonly $loading = signal(false);
    private readonly $busy = signal(false);

    public async load(publicId: string): Promise<void> {
        this.$loading.set(true);
        try {
            this.$detail.set(await firstValueFrom(this.users.getDetail(publicId)));
        } finally {
            this.$loading.set(false);
        }
    }

    public async mute(rule: string, reason: string, endDate: Date): Promise<void> {
        await this.createSanction("mute", rule, reason, endDate);
    }

    public async ban(rule: string, reason: string, endDate: Date | null): Promise<void> {
        await this.createSanction("ban", rule, reason, endDate);
    }

    public async revoke(publicId: string): Promise<void> {
        const user = this.$detail();
        if (!user) {
            return;
        }
        this.$busy.set(true);
        try {
            await firstValueFrom(this.sanctions.revoke(publicId));
            await this.load(user.publicId);
        } finally {
            this.$busy.set(false);
        }
    }

    public async setSiteRole(code: string): Promise<void> {
        const user = this.$detail();
        if (!user) {
            return;
        }
        this.$busy.set(true);
        try {
            await firstValueFrom(this.roles.updateSiteRole({ targetPublicId: user.publicId, code }));
            await this.load(user.publicId);
        } finally {
            this.$busy.set(false);
        }
    }

    public async setGameRole(gameUrlValue: string, code: string | null): Promise<void> {
        const user = this.$detail();
        if (!user) {
            return;
        }
        this.$busy.set(true);
        try {
            await firstValueFrom(this.roles.updateGameRole({ targetPublicId: user.publicId, gameUrlValue, code }));
            await this.load(user.publicId);
        } finally {
            this.$busy.set(false);
        }
    }

    private async createSanction(kind: string, rule: string, entitled: string, endDate: Date | null): Promise<void> {
        const user = this.$detail();
        if (!user) {
            return;
        }
        this.$busy.set(true);
        try {
            await firstValueFrom(
                this.sanctions.create({
                    targetPublicId: user.publicId,
                    kind,
                    rule,
                    entitled,
                    endDate: endDate?.toISOString() ?? null,
                }),
            );
            await this.load(user.publicId);
        } finally {
            this.$busy.set(false);
        }
    }
}
