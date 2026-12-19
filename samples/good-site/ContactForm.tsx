import Link from "next/link";
import { useForm } from "react-hook-form";

type Inputs = { fullName: string; email: string; newsletter: boolean };

export function ContactForm() {
  const { register, handleSubmit } = useForm<Inputs>();

  return (
    <form onSubmit={handleSubmit((data) => console.log(data))} className="space-y-4">
      <input {...register("fullName")} placeholder="Full name" />
      <input type="email" {...register("email", { required: true })} placeholder="Email" />

      <p className="text-sm">
        We use these details only to answer you. See our <Link href="/privacy">privacy notice</Link>.
      </p>

      <label className="flex gap-2">
        <input type="checkbox" {...register("newsletter")} />
        Send me the newsletter and special offers (optional)
      </label>

      <button type="submit">Send</button>
    </form>
  );
}
