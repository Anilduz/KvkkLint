import { useForm } from "react-hook-form";

type Inputs = { fullName: string; email: string; newsletter: boolean };

// A form exactly like the ones an AI assistant tends to produce in one shot.
export function ContactForm() {
  const { register, handleSubmit } = useForm<Inputs>();

  return (
    <form onSubmit={handleSubmit((data) => console.log(data))} className="space-y-4">
      <input {...register("fullName")} placeholder="Full name" />
      <input type="email" {...register("email", { required: true })} placeholder="Email" />

      {/* KVKK004: marketing opt-in ticked by default */}
      <label className="flex gap-2">
        <input type="checkbox" {...register("newsletter")} defaultChecked={true} />
        Send me the newsletter and special offers
      </label>

      <button type="submit">Send</button>
    </form>
  );
}
