import { Button, Stack, Text, TextInput } from "@mantine/core";
import { useSignInForm } from "../../hooks/account/useSignInForm";
import { t } from "../../i18n/translations";

interface Props {
  onSignedIn: () => void;
}

export function SignInForm({ onSignedIn }: Props) {
  const { sentTo, changeEmail, email, code } = useSignInForm(onSignedIn);

  if (sentTo) {
    return (
      <form noValidate onSubmit={code.onSubmit}>
        <Stack>
          <Text size="sm">{t.account.codeSent(sentTo)}</Text>
          <TextInput
            {...code.register("code", code.rules)}
            label={t.account.code}
            inputMode="numeric"
            autoComplete="one-time-code"
            maxLength={6}
            error={code.errors.code?.message}
            data-autofocus
          />
          <div className="flex justify-end gap-3">
            <Button
              variant="default"
              onClick={changeEmail}
              disabled={code.isSubmitting}
            >
              {t.account.useDifferentEmail}
            </Button>
            <Button type="submit" loading={code.isSubmitting}>
              {t.account.signIn}
            </Button>
          </div>
        </Stack>
      </form>
    );
  }

  return (
    <form noValidate onSubmit={email.onSubmit}>
      <Stack>
        <TextInput
          {...email.register("email", email.rules)}
          label={t.account.email}
          description={t.account.emailHelp}
          type="email"
          autoComplete="email"
          error={email.errors.email?.message}
          data-autofocus
        />
        <div className="flex justify-end">
          <Button type="submit" loading={email.isSubmitting}>
            {t.account.sendCode}
          </Button>
        </div>
      </Stack>
    </form>
  );
}
