<template>
  <section class="newsletter">
    <h2>Bültenimize katılın</h2>
    <form @submit.prevent="subscribe">
      <input v-model="email" type="email" placeholder="E-posta adresiniz" />
      <label>
        <!-- KVKK004: İYS consent pre-checked -->
        <input type="checkbox" v-model="iys" :checked="true" />
        Kampanya ve duyurular için ticari elektronik ileti almak istiyorum.
      </label>
      <a href="/kvkk-aydinlatma">Aydınlatma Metni</a>
      <button type="submit">Abone ol</button>
    </form>
  </section>
</template>

<script setup lang="ts">
import { ref } from "vue";

const email = ref("");
const iys = ref(true);
function subscribe() {}
</script>
