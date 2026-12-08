import { useState } from "react";
import { useForm } from "react-hook-form";
import { useStartEmailSignIn, useVerifyEmailCode } from "../../api/auth";
import { ApiError } from "../../api/client";
import { getLanguage, t } from "../../i18n/translations";

interface EmailValues {
  email: string;
}

interface CodeValues {
  code: string;
}

const EMAIL_MAX_LENGTH = 254;

function requestErrorMessage(error: unknown) {
  if (!(error instanceof ApiError)) {
    return t.account.errors.offline;
  }

  if (error.status === 429) {
    return t.account.errors.tooManyAttempts;
  }

  return t.account.errors.failed;
}

export function useSignInForm(onSignedIn: () => void) {
  const startSignIn = useStartEmailSignIn();
  const verifyCode = useVerifyEmailCode();
  const [sentTo, setSentTo] = useState<string | null>(null);
  const emailForm = useForm<EmailValues>({ defaultValues: { email: "" } });
  const codeForm = useForm<CodeValues>({ defaultValues: { code: "" } });

  const emailRules = {
    required: t.account.errors.emailRequired,
    maxLength: {
      value: EMAIL_MAX_LENGTH,
      message: t.account.errors.emailInvalid,
    },
    pattern: {
      value: /^\s*\S+@\S+\.\S+\s*$/,
      message: t.account.errors.emailInvalid,
    },
  };

  const codeRules = {
    required: t.account.errors.codeInvalid,
    pattern: {
      value: /^\s*\d{6}\s*$/,
      message: t.account.errors.codeInvalid,
    },
  };

  const submitEmail = emailForm.handleSubmit(async ({ email }) => {
    const address = email.trim().toLowerCase();
    try {
      await startSignIn.mutateAsync({
        email: address,
        language: getLanguage(),
      });
      codeForm.reset();
      setSentTo(address);
    } catch (error) {
      emailForm.setError("email", {
        message:
          error instanceof ApiError && error.status === 400
            ? t.account.errors.emailInvalid
            : requestErrorMessage(error),
      });
    }
  });

  const submitCode = codeForm.handleSubmit(async ({ code }) => {
    if (!sentTo) {
      return;
    }

    try {
      await verifyCode.mutateAsync({
        email: sentTo,
        code: code.trim(),
      });
      onSignedIn();
    } catch (error) {
      codeForm.setError("code", {
        message:
          error instanceof ApiError && error.status === 401
            ? t.account.errors.wrongCode
            : requestErrorMessage(error),
      });
    }
  });

  const changeEmail = () => {
    setSentTo(null);
  };

  return {
    sentTo,
    changeEmail,
    email: {
      register: emailForm.register,
      rules: emailRules,
      errors: emailForm.formState.errors,
      isSubmitting: emailForm.formState.isSubmitting,
      onSubmit: submitEmail,
    },
    code: {
      register: codeForm.register,
      rules: codeRules,
      errors: codeForm.formState.errors,
      isSubmitting: codeForm.formState.isSubmitting,
      onSubmit: submitCode,
    },
  };
}
