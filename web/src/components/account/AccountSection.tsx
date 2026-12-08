import { Button, Modal, Skeleton, Stack, Text } from "@mantine/core";
import { useDisclosure } from "@mantine/hooks";
import { IconLogin, IconLogout } from "@tabler/icons-react";
import { SignInForm } from "./SignInForm";
import { useAccountQuery, useSignOut } from "../../api/auth";
import { t } from "../../i18n/translations";

export function AccountSection() {
  const { data: account, isPaused, isError } = useAccountQuery();
  const signOut = useSignOut();
  const [signInOpened, { open: openSignIn, close: closeSignIn }] =
    useDisclosure(false);

  // Not known yet. Paused means offline: the check runs again once the
  // connection is back.
  if (account === undefined) {
    return isPaused || isError ? (
      <Text size="sm" c="dimmed">
        {t.account.unavailable}
      </Text>
    ) : (
      <Skeleton h={36} radius="md" />
    );
  }

  if (account) {
    return (
      <Stack gap="xs">
        <Text size="sm" truncate>
          {t.account.signedInAs(account.email)}
        </Text>
        <Button
          variant="default"
          fullWidth
          justify="flex-start"
          leftSection={<IconLogout size={18} />}
          loading={signOut.isPending}
          onClick={() => signOut.mutate()}
        >
          {t.account.signOut}
        </Button>
        {signOut.isError && (
          <Text size="sm" c="red">
            {t.account.errors.signOutFailed}
          </Text>
        )}
      </Stack>
    );
  }

  return (
    <>
      <Button
        variant="default"
        fullWidth
        justify="flex-start"
        leftSection={<IconLogin size={18} />}
        onClick={openSignIn}
      >
        {t.account.signIn}
      </Button>
      <Modal
        centered
        opened={signInOpened}
        onClose={closeSignIn}
        title={t.account.signIn}
      >
        <SignInForm onSignedIn={closeSignIn} />
      </Modal>
    </>
  );
}
